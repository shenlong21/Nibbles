(() => {
  const themes = window.NIBBLES_THEMES || [];
  const theme = themes[0];
  const modeToggle = document.getElementById('mode-toggle');
  const modeGlyph = document.getElementById('mode-glyph');
  const modeLabel = document.getElementById('mode-label');
  const tokenStrip = document.getElementById('token-strip');

  let currentMode = localStorage.getItem('nibbles.mode') === 'light' ? 'light' : 'dark';

  function contrastOn(hex) {
    const clean = (hex || '').replace('#', '');
    if (clean.length !== 6) return '#FFFFFF';
    const r = parseInt(clean.slice(0, 2), 16);
    const g = parseInt(clean.slice(2, 4), 16);
    const b = parseInt(clean.slice(4, 6), 16);
    const yiq = (r * 299 + g * 587 + b * 114) / 1000;
    return yiq >= 155 ? '#0D1017' : '#FFFFFF';
  }

  function applyMode(mode) {
    if (!theme) return;
    const validMode = mode === 'light' ? 'light' : 'dark';
    const p = theme[validMode];
    const root = document.documentElement.style;

    root.setProperty('--ground', p.ground);
    root.setProperty('--frame', p.frame);
    root.setProperty('--panel', p.panel);
    root.setProperty('--tile', p.tile);
    root.setProperty('--popup', p.popup);
    root.setProperty('--border', p.border);
    root.setProperty('--text', p.text);
    root.setProperty('--muted', p.muted);
    root.setProperty('--accent', p.accent);
    root.setProperty('--accent-fg', contrastOn(p.accent));
    root.setProperty('--glance', p.glance);
    root.setProperty('--red', p.red);
    root.setProperty('--orange', p.orange);
    root.setProperty('--yellow', p.yellow);
    root.setProperty('--green', p.green);
    root.setProperty('--cyan', p.cyan);
    root.setProperty('--blue', p.blue);
    root.setProperty('--purple', p.purple);
    root.setProperty('--pink', p.pink);
    root.setProperty('--comment', p.comment);
    root.setProperty('--chip', p.chip);
    root.setProperty('--chip-text', p.chipText);
    root.setProperty('--row', p.row);

    const metaTheme = document.querySelector('meta[name="theme-color"]');
    if (metaTheme) metaTheme.setAttribute('content', p.ground);

    currentMode = validMode;
    localStorage.setItem('nibbles.mode', currentMode);

    if (modeToggle && modeGlyph && modeLabel) {
      const next = validMode === 'dark' ? 'light' : 'dark';
      modeToggle.title = `Switch to ${next} theme`;
      modeToggle.setAttribute('aria-label', `Switch to ${next} theme`);
      modeGlyph.textContent = validMode === 'dark' ? '☾' : '☀';
      modeLabel.textContent = validMode === 'dark' ? 'Dark' : 'Light';
    }

    if (tokenStrip) {
      const pairs = [
        ['ground', p.ground],
        ['panel', p.panel],
        ['accent', p.accent],
        ['glance', p.glance],
        ['green', p.green],
        ['cyan', p.cyan],
        ['blue', p.blue],
      ];
      tokenStrip.innerHTML = pairs.map(([k, hex]) =>
        `<span class="token-swatch"><span class="swatch-dot" style="background:${hex}"></span>${k} ${hex}</span>`
      ).join('');
    }
  }

  modeToggle?.addEventListener('click', () => applyMode(currentMode === 'dark' ? 'light' : 'dark'));
  applyMode(currentMode);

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

  // Panel 1: SSH profile switcher
  const sshItems = document.querySelectorAll('.conn-item');
  const statusEl = document.getElementById('preview-status');
  sshItems.forEach(btn => {
    btn.addEventListener('click', () => {
      sshItems.forEach(x => x.classList.remove('selected'));
      btn.classList.add('selected');
      document.getElementById('ssh-target').textContent = btn.dataset.host;
      document.getElementById('ssh-fp').textContent = btn.dataset.fp;
      document.getElementById('ssh-os').textContent = btn.dataset.os;
      document.getElementById('ssh-path').textContent = btn.dataset.path;
      if (statusEl) statusEl.innerHTML = `<span class="status-dot"></span> Connected · ${btn.dataset.host}`;
    });
  });
  document.getElementById('ssh-connect-btn')?.addEventListener('click', () => {
    document.getElementById('tab-sftp')?.click();
  });

  // Panel 2: SFTP row inspector
  const sftpRows = document.querySelectorAll('.sftp-row:not(.sftp-head)');
  const sftpNote = document.getElementById('sftp-note');
  sftpRows.forEach(row => {
    row.addEventListener('click', () => {
      sftpRows.forEach(r => r.classList.remove('active'));
      row.classList.add('active');
      if (sftpNote) sftpNote.innerHTML = `<span class="c-cyan">${row.dataset.file}</span> — ${row.dataset.note}`;
    });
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
    transferState.textContent = 'Uploading temp copy…';
    transferPct.textContent = '0%';
    setTimeout(() => { transferBar.style.width = '68%'; transferPct.textContent = '68%'; }, 160);
    setTimeout(() => {
      transferBar.style.width = '92%';
      transferPct.textContent = '92%';
      transferState.textContent = 'Swapping & reading back…';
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
