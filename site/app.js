(() => {
  const byId = id => document.getElementById(id);

  // The theme's button and the footer's swatches follow theme.js.
  const modeToggle = byId('mode-toggle');
  const tokenStrip = byId('token-strip');
  function showMode() {
    const { mode, palette } = window.NibblesTheme;
    const next = mode === 'dark' ? 'light' : 'dark';
    modeToggle.title = `Switch to ${next} theme`;
    modeToggle.setAttribute('aria-label', modeToggle.title);
    byId('mode-glyph').textContent = mode === 'dark' ? '☾' : '☀';
    byId('mode-label').textContent = mode === 'dark' ? 'Dark' : 'Light';
    if (palette && tokenStrip) {
      tokenStrip.innerHTML = ['ground', 'panel', 'accent', 'glance', 'green', 'cyan', 'blue'].map(name =>
        `<span class="token-swatch"><span class="swatch-dot" style="background:${palette[name]}"></span>${name} ${palette[name]}</span>`
      ).join('');
    }
  }
  modeToggle.addEventListener('click', () => window.NibblesTheme.toggle());
  document.addEventListener('nibbles:mode', showMode);
  showMode();

  // The menu on a narrow window
  const menuToggle = byId('menu-toggle');
  const nav = byId('site-nav');
  function openMenu(open) {
    nav.classList.toggle('open', open);
    menuToggle.setAttribute('aria-expanded', String(open));
  }
  menuToggle.addEventListener('click', () => openMenu(!nav.classList.contains('open')));
  nav.addEventListener('click', e => { if (e.target.closest('a')) openMenu(false); });
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && nav.classList.contains('open')) {
      openMenu(false);
      menuToggle.focus();
    }
  });

  // Accessible tab groups with keyboard arrows / Home / End
  function wireTabs(tablistSelector) {
    document.querySelectorAll(tablistSelector).forEach(list => {
      const tabs = Array.from(list.querySelectorAll('[role="tab"]'));
      function activate(tab) {
        tabs.forEach(t => {
          const on = t === tab;
          t.setAttribute('aria-selected', on ? 'true' : 'false');
          t.tabIndex = on ? 0 : -1;
          const panel = document.getElementById(t.getAttribute('aria-controls'));
          if (panel) {
            panel.hidden = !on;
            panel.classList.toggle('active', on);
          }
        });
      }
      tabs.forEach((tab, idx) => {
        tab.addEventListener('click', () => activate(tab));
        tab.addEventListener('keydown', e => {
          let next = null;
          if (e.key === 'ArrowRight') next = (idx + 1) % tabs.length;
          else if (e.key === 'ArrowLeft') next = (idx - 1 + tabs.length) % tabs.length;
          else if (e.key === 'Home') next = 0;
          else if (e.key === 'End') next = tabs.length - 1;
          if (next !== null) {
            e.preventDefault();
            tabs[next].focus();
            activate(tabs[next]);
          }
        });
      });
    });
  }
  wireTabs('[role="tablist"]');

  // Panels 1 and 2: the connection picked in the first is the server whose folder the second lists.
  const DIR = 'Directory · double-click or Enter opens it; Backspace or Alt+Up goes up.';
  const FILE = 'Opens in the editor; Ctrl+S writes a checked copy beside it and swaps it in whole.';
  const RUN = 'Script · Run in its menu, or F5 when open, runs it in the server\'s terminal and shows its exit code.';
  const row = (mode, owner, size, modified, name, note, colour) => ({ mode, owner, size, modified, name, note, colour });
  const dir = (owner, modified, name) => row('drwxr-xr-x', owner, '4096', modified, `${name}/`, DIR, 'c-blue');
  const LISTINGS = {
    web01: [
      dir('root root', 'Dec 16 23:48', 'sites-available'),
      row('-rw-r--r--', 'root root', '629', 'Dec 14 21:48', 'nginx.conf', FILE, 'c-text'),
      row('-rw-r-----', 'root root', '61', 'Nov 16 00:48', 'ssl.conf', 'A save keeps the file\'s permissions and follows a symbolic link.', 'c-text'),
      row('-rwxr-xr-x', 'admin ops', '1420', 'Dec 18 14:12', 'reload-check.sh', RUN, 'c-green'),
      row('-rw-r--r--', 'root root', '629', 'Dec 05 00:48', 'nginx.conf.bak', 'Rename (F2), Cut and Paste, Delete (asked first), Copy as user@host:/path.', 'c-muted'),
    ],
    db01: [
      dir('postgres postgres', 'Dec 11 09:20', 'conf.d'),
      row('-rw-r--r--', 'postgres postgres', '29814', 'Dec 11 09:22', 'postgresql.conf', FILE, 'c-text'),
      row('-rw-r-----', 'postgres postgres', '5002', 'Nov 28 17:05', 'pg_hba.conf', FILE, 'c-text'),
      row('-rwxr-xr-x', 'ops ops', '880', 'Dec 17 08:31', 'check-replica.sh', RUN, 'c-green'),
    ],
    edge02: [
      dir('deploy deploy', 'Dec 18 11:02', 'releases'),
      row('-rw-r--r--', 'deploy deploy', '412', 'Dec 18 11:02', 'app.env.example', FILE, 'c-text'),
      row('-rwxr-xr-x', 'deploy deploy', '1966', 'Dec 18 10:57', 'deploy.sh', RUN, 'c-green'),
    ],
    files01: [
      dir('root root', 'Dec 19 02:00', 'daily'),
      dir('root root', 'Dec 14 02:00', 'weekly'),
      row('-rw-r--r--', 'root root', '1733', 'Dec 19 02:04', 'backup.log', FILE, 'c-text'),
      row('-rwxr-xr-x', 'admin admin', '2410', 'Dec 02 16:40', 'prune-old.sh', RUN, 'c-green'),
    ],
  };

  const sshItems = document.querySelectorAll('.conn-item');
  const sftpNote = byId('sftp-note');

  function pickRow(button, entry) {
    byId('sftp-rows').querySelectorAll('.sftp-row').forEach(each => each.classList.toggle('active', each === button));
    const name = document.createElement('span');
    name.className = 'c-cyan';
    name.textContent = entry.name;
    sftpNote.replaceChildren(name, ` · ${entry.note}`);
  }

  function pickServer(button) {
    const name = button.querySelector('.conn-name').textContent;
    sshItems.forEach(each => {
      each.classList.toggle('selected', each === button);
      each.setAttribute('aria-pressed', String(each === button));
    });
    byId('ssh-target').textContent = button.dataset.host;
    byId('ssh-fp').textContent = button.dataset.fp;
    byId('ssh-os').textContent = button.dataset.os;
    byId('ssh-path').textContent = button.dataset.path;
    byId('preview-status').lastChild.textContent = ` Demo · ${button.dataset.host}`;
    byId('sftp-crumbs').textContent = [name, ...button.dataset.path.split('/').filter(Boolean)].join('  /  ');
    const rows = LISTINGS[name].map(entry => {
      const each = document.createElement('button');
      each.type = 'button';
      each.className = 'sftp-row';
      for (const [text, colour] of [[entry.mode, entry.colour === 'c-green' ? 'c-green' : 'c-muted'], [entry.owner], [entry.size], [entry.modified], [entry.name, entry.colour]]) {
        const cell = document.createElement('span');
        cell.textContent = text;
        if (colour) cell.className = colour;
        each.append(cell);
      }
      each.addEventListener('click', () => pickRow(each, entry));
      return each;
    });
    byId('sftp-rows').replaceChildren(...rows);
    pickRow(rows[1], LISTINGS[name][1]);
  }
  sshItems.forEach(button => button.addEventListener('click', () => pickServer(button)));
  pickServer(sshItems[0]);
  byId('ssh-connect-btn').addEventListener('click', () => {
    byId('tab-sftp').click();
    byId('tab-sftp').focus();
  });

  // Panel 3: Simulate drag-and-drop atomic transfer
  const transferBtn = document.getElementById('simulate-transfer');
  const transferBar = document.getElementById('transfer-bar');
  const transferState = document.getElementById('transfer-state');
  const transferPct = document.getElementById('transfer-pct');
  transferBtn?.addEventListener('click', () => {
    if (!transferBar || !transferState || !transferPct) return;
    transferBtn.disabled = true;
    transferBar.style.width = '0%';
    transferState.textContent = 'Uploading a copy…';
    transferPct.textContent = '0%';
    setTimeout(() => { transferBar.style.width = '68%'; transferPct.textContent = '68%'; }, 160);
    setTimeout(() => {
      transferBar.style.width = '92%';
      transferPct.textContent = '92%';
      transferState.textContent = 'Swapping in, reading back…';
    }, 520);
    setTimeout(() => {
      transferBar.style.width = '100%';
      transferPct.textContent = '100%';
      transferState.textContent = 'Verified ✓';
      transferBtn.disabled = false;
    }, 900);
  });

  // Panel 4: F5 simulated run
  const runBtn = document.getElementById('run-f5');
  const termOut = document.getElementById('terminal-out');
  runBtn?.addEventListener('click', () => {
    if (!termOut) return;
    const now = new Date().toTimeString().slice(0, 8);
    termOut.innerHTML = `
      <div class="c-muted">PS C:\\ops-scripts&gt; .\\Get-DiskReport.ps1</div>
      <div>[${now}] Reading inventory from servers.json</div>
      <div>[${now}] Checking web01, db01, files01, web02…</div>
      <div>web01.example.test &nbsp; /var/log &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; 20 &nbsp; 2.10 &nbsp; 10.50 &nbsp; <span class="c-yellow">LOW</span></div>
      <div>db01.example.test &nbsp;&nbsp; /var/lib/pgsql &nbsp;&nbsp; 500 61.50 &nbsp; 12.30 &nbsp; <span class="c-yellow">LOW</span></div>
      <div class="c-green">[${now}] Done: 8 disks on 4 servers, 2 low.</div>
    `;
  });

  // Copy buttons
  document.querySelectorAll('.copy-btn').forEach(btn => {
    btn.addEventListener('click', async () => {
      const target = document.getElementById(btn.dataset.copy);
      if (!target) return;
      try {
        await navigator.clipboard.writeText(target.textContent.trim());
        const old = btn.textContent;
        btn.textContent = 'Copied';
        setTimeout(() => { btn.textContent = old; }, 1400);
      } catch {
        btn.textContent = 'Select & Ctrl+C';
        setTimeout(() => { btn.textContent = 'Copy'; }, 1800);
      }
    });
  });

  // Screenshot lightbox
  const lightbox = document.getElementById('lightbox');
  const lbImg = document.getElementById('lightbox-img');
  const lbCap = document.getElementById('lightbox-caption');
  document.querySelectorAll('.shot-btn').forEach(btn => {
    btn.addEventListener('click', () => {
      if (!lightbox || !lbImg || !lbCap) return;
      lbImg.src = btn.dataset.src;
      lbImg.alt = btn.dataset.alt || '';
      lbCap.textContent = btn.dataset.alt || '';
      lightbox.showModal();
    });
  });
  document.getElementById('lightbox-close')?.addEventListener('click', () => lightbox?.close());
  lightbox?.addEventListener('click', e => {
    if (e.target === lightbox) lightbox.close();
  });
})();
