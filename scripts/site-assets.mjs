// Makes the site's fonts: the letters the page needs of each font, as WOFF2, into site/assets/fonts.
//   node scripts/site-assets.mjs font <in.ttf> <out.woff2>
// Needs Node alone. A glyph the page does not need is emptied (its number stays, so every other table stands), and the
// tables a page does without (substitutions, hinting programs) are left out.
import { readFileSync, writeFileSync } from 'node:fs';
import { brotliCompressSync, constants } from 'node:zlib';

// Basic Latin, Latin-1, and the marks the page uses.
const KEEP = new Set();
for (let c = 0x20; c <= 0x7e; c++) KEEP.add(c);
for (let c = 0xa0; c <= 0xff; c++) KEEP.add(c);
for (const c of '–—‘’“”•…←→↑↓−×✓✕☾☀☰▶≤≥') KEEP.add(c.codePointAt(0));

const [, , what, from, to] = process.argv;
if (what !== 'font' || !from || !to) {
  console.error('node scripts/site-assets.mjs font <in.ttf> <out.woff2>');
  process.exit(1);
}

const font = readFileSync(from);
const tables = new Map();
for (let i = 0; i < font.readUInt16BE(4); i++) {
  const at = 12 + i * 16;
  const start = font.readUInt32BE(at + 8);
  tables.set(font.toString('latin1', at, at + 4), font.subarray(start, start + font.readUInt32BE(at + 12)));
}

function mapped(cmap) {
  const found = new Map();
  for (let i = 0; i < cmap.readUInt16BE(2); i++) {
    const t = cmap.subarray(cmap.readUInt32BE(4 + i * 8 + 4));
    const format = t.readUInt16BE(0);
    if (format === 4) {
      const x2 = t.readUInt16BE(6);
      for (let s = 0; s < x2; s += 2) {
        const end = t.readUInt16BE(14 + s);
        const start = t.readUInt16BE(16 + x2 + s);
        const delta = t.readUInt16BE(16 + 2 * x2 + s);
        const rangeAt = 16 + 3 * x2 + s;
        const range = t.readUInt16BE(rangeAt);
        for (let c = start; c <= end && c !== 0xffff; c++) {
          let glyph = c;
          if (range) {
            glyph = t.readUInt16BE(rangeAt + range + (c - start) * 2);
            if (!glyph) continue;
          }
          found.set(c, (glyph + delta) & 0xffff);
        }
      }
    } else if (format === 12) {
      for (let g = 0; g < t.readUInt32BE(12); g++) {
        const at = 16 + g * 12;
        const start = t.readUInt32BE(at);
        for (let c = start; c <= t.readUInt32BE(at + 4); c++) found.set(c, t.readUInt32BE(at + 8) + c - start);
      }
    }
  }
  return found;
}

const long = tables.get('head').readInt16BE(50) === 1;
const loca = tables.get('loca');
const glyf = tables.get('glyf');
const count = tables.get('maxp').readUInt16BE(4);
const offset = g => (long ? loca.readUInt32BE(g * 4) : loca.readUInt16BE(g * 2) * 2);
const map = mapped(tables.get('cmap'));

// The glyphs of the letters kept, and those they are put together from.
const wanted = new Set([0]);
const add = g => {
  if (wanted.has(g)) return;
  wanted.add(g);
  const data = glyf.subarray(offset(g), offset(g + 1));
  if (data.length < 10 || data.readInt16BE(0) >= 0) return;
  for (let at = 10, more = true; more;) {
    const flags = data.readUInt16BE(at);
    add(data.readUInt16BE(at + 2));
    at += 4 + (flags & 1 ? 4 : 2) + (flags & 8 ? 2 : flags & 0x40 ? 4 : flags & 0x80 ? 8 : 0);
    more = (flags & 0x20) !== 0;
  }
};
const letters = [...KEEP].filter(c => map.has(c)).sort((a, b) => a - b);
letters.forEach(c => add(map.get(c)));

const parts = [];
const newLoca = Buffer.alloc((count + 1) * 4);
let size = 0;
for (let g = 0; g < count; g++) {
  newLoca.writeUInt32BE(size, g * 4);
  if (!wanted.has(g)) continue;
  const data = glyf.subarray(offset(g), offset(g + 1));
  const padded = Buffer.alloc((data.length + 3) & ~3);
  data.copy(padded);
  parts.push(padded);
  size += padded.length;
}
newLoca.writeUInt32BE(size, count * 4);

// A cmap of the letters kept, one group each (format 12).
const cmap = Buffer.alloc(12 + 16 + letters.length * 12);
cmap.writeUInt16BE(1, 2);
cmap.writeUInt16BE(3, 4);
cmap.writeUInt16BE(10, 6);
cmap.writeUInt32BE(12, 8);
cmap.writeUInt16BE(12, 12);
cmap.writeUInt32BE(16 + letters.length * 12, 16);
cmap.writeUInt32BE(letters.length, 24);
letters.forEach((c, i) => {
  cmap.writeUInt32BE(c, 28 + i * 12);
  cmap.writeUInt32BE(c, 32 + i * 12);
  cmap.writeUInt32BE(map.get(c), 36 + i * 12);
});

const head = Buffer.from(tables.get('head'));
head.writeInt16BE(1, 50);
head.writeUInt16BE(head.readUInt16BE(16) | 0x0800, 16); // converted losslessly, as WOFF2 asks
head.writeUInt32BE(0, 8);
const post = Buffer.from(tables.get('post').subarray(0, 32));
post.writeUInt32BE(0x00030000, 0); // no glyph names

const out = new Map([
  ['OS/2', tables.get('OS/2')], ['cmap', cmap], ['glyf', Buffer.concat(parts)], ['head', head], ['hhea', tables.get('hhea')],
  ['hmtx', tables.get('hmtx')], ['loca', newLoca], ['maxp', tables.get('maxp')], ['name', tables.get('name')], ['post', post],
]);
if (tables.has('GPOS')) out.set('GPOS', tables.get('GPOS'));

// The whole font's sum, in head, over the tables as an ordinary font file would hold them.
const names = [...out.keys()].sort();
const sum = b => {
  let s = 0;
  for (let i = 0; i < b.length; i += 4) {
    let word = 0;
    for (let k = 0; k < 4; k++) word = word * 256 + (b[i + k] ?? 0);
    s = (s + word) >>> 0;
  }
  return s;
};
const directory = Buffer.alloc(12 + names.length * 16);
directory.writeUInt32BE(0x00010000, 0);
directory.writeUInt16BE(names.length, 4);
const power = Math.floor(Math.log2(names.length));
directory.writeUInt16BE(16 << power, 6);
directory.writeUInt16BE(power, 8);
directory.writeUInt16BE(names.length * 16 - (16 << power), 10);
let place = directory.length;
let total = 0;
names.forEach((name, i) => {
  const data = out.get(name);
  const at = 12 + i * 16;
  directory.write(name, at, 'latin1');
  directory.writeUInt32BE(sum(data), at + 4);
  directory.writeUInt32BE(place, at + 8);
  directory.writeUInt32BE(data.length, at + 12);
  place += (data.length + 3) & ~3;
  total = (total + sum(data)) >>> 0;
});
head.writeUInt32BE((0xb1b0afba - ((total + sum(directory)) >>> 0)) >>> 0, 8);

// WOFF2: the known tables' numbers, glyf and loca as they are (transform 3), and one Brotli stream.
const KNOWN = { cmap: 0, head: 1, hhea: 2, hmtx: 3, maxp: 4, name: 5, 'OS/2': 6, post: 7, glyf: 10, loca: 11, GPOS: 27 };
const base128 = n => {
  const bytes = [n & 0x7f];
  while ((n >>>= 7)) bytes.unshift((n & 0x7f) | 0x80);
  return bytes;
};
const order = names.filter(n => n !== 'loca').flatMap(n => (n === 'glyf' ? ['glyf', 'loca'] : [n]));
const entries = Buffer.from(order.flatMap(n => [KNOWN[n] | (n === 'glyf' || n === 'loca' ? 0xc0 : 0), ...base128(out.get(n).length)]));
const plain = Buffer.concat(order.map(n => out.get(n)));
const packed = brotliCompressSync(plain, {
  params: { [constants.BROTLI_PARAM_MODE]: constants.BROTLI_MODE_FONT, [constants.BROTLI_PARAM_QUALITY]: 11, [constants.BROTLI_PARAM_SIZE_HINT]: plain.length },
});
const header = Buffer.alloc(48);
header.write('wOF2', 0, 'latin1');
header.writeUInt32BE(0x00010000, 4);
header.writeUInt16BE(order.length, 12);
header.writeUInt32BE(place, 16);
header.writeUInt32BE(packed.length, 20);
header.writeUInt16BE(1, 24);
const body = Buffer.concat([header, entries, packed]);
const file = Buffer.concat([body, Buffer.alloc((4 - (body.length % 4)) % 4)]);
file.writeUInt32BE(file.length, 8);
writeFileSync(to, file);
console.log(`${to}: ${letters.length} letters, ${file.length} bytes`);
