(() => {
  'use strict';
  const english = document.documentElement.lang === 'en';
  const localize = (de, en) => english ? en : de;
  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];

  // Navigation and theme work identically under a Pages subpath or a local file.
  const menu = $('#hamburger');
  const nav = $('#nav');
  function openMenu(open) {
    menu.setAttribute('aria-expanded', String(open));
    menu.setAttribute('aria-label', open ? localize('Menü schließen', "Close menu") : localize('Menü öffnen', "Open menu"));
    nav.classList.toggle('active', open);
  }
  menu.addEventListener('click', () => openMenu(!nav.classList.contains('active')));
  document.addEventListener('click', event => {
    if (!menu.contains(event.target) && nav.classList.contains('active')) openMenu(false);
  });
  document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && nav.classList.contains('active')) {
      openMenu(false);
      menu.focus();
    }
  });
  matchMedia('(max-width: 960px)').addEventListener('change', () => openMenu(false));
  const links = $$('#nav a[href^="#"]');
  const sections = links.map(link => $(link.hash));
  function updateLinks() {
    const current = sections.find(s => s.getBoundingClientRect().top <= 148 && s.getBoundingClientRect().bottom > 148);
    links.forEach((link, index) => {
      if (current === sections[index]) link.setAttribute('aria-current', 'location');
      else link.removeAttribute('aria-current');
    });
  }
  window.addEventListener('scroll', updateLinks, {passive: true});
  updateLinks();

  const theme = $('#theme');
  const root = document.documentElement;
  function labelTheme() {
    const light = root.dataset.theme === 'light';
    theme.title = light ? localize('Dunkles Design aktivieren', "Switch to dark mode") : localize('Helles Design aktivieren', "Switch to light mode");
    theme.setAttribute('aria-label', theme.title);
    $('meta[name=theme-color]').content = light ? '#f8fafc' : '#080a10';
  }
  labelTheme();
  theme.addEventListener('click', () => {
    root.dataset.theme = root.dataset.theme === 'light' ? 'dark' : 'light';
    try { localStorage.setItem('lichtkaje-theme', root.dataset.theme); } catch {}
    labelTheme();
  });

  $$('dialog').forEach(dialog => {
    $('[data-close]', dialog).addEventListener('click', () => dialog.close());
    dialog.addEventListener('click', event => {
      if (event.target !== dialog) return;
      const r = dialog.getBoundingClientRect();
      if (event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom) dialog.close();
    });
  });
  $('#privacy-open').addEventListener('click', () => $('#privacy').showModal());

  const gallery = english ? [
    ['uebersicht-en','Overview','Connect your iPhone over USB and choose a destination.'],
    ['jahre-en','Years','Open a year to browse its months or select the entire year.'],
    ['monate-en','Months','Select whole months or open a month in the grid.'],
    ['raster-en','Grid','Select individual photos using thumbnails.'],
    ['liste-en','List','Compare originals, edits and related files in the details panel.'],
    ['senden-en','Send to iPhone','Drop files into the window and select your iPhone on Wi-Fi.']
  ] : [
    ['uebersicht','Übersicht','Verbinde dein iPhone per USB und wähle den Zielordner für die Kopien.'],
    ['jahre','Jahre','Öffne ein Jahr, um seine Monate zu sehen, oder markiere das ganze Jahr.'],
    ['monate','Monate','Wähle ganze Monate aus oder öffne einen Monat im Raster.'],
    ['raster','Raster','Markiere einzelne Aufnahmen anhand der Vorschaubilder.'],
    ['liste','Liste','Vergleiche Original, Bearbeitung und zugehörige Dateien in den Details.'],
    ['senden','An iPhone senden','Ziehe Dateien ins Fenster und wähle dein iPhone im WLAN aus.']
  ];
  const tabs = $$('.switcher button');
  const viewer = $('#viewer');
  let selected = 2;
  let enlarged = 2;
  function showScreen(num, large = false) {
    const index = (num + gallery.length) % gallery.length;
    const [file, name, hint] = gallery[index];
    const img = $(large ? '#viewer-image' : '#screen-image');
    img.src = 'assets/' + file + '.png';
    img.alt = 'Lichtkaje – ' + name + localize(' mit Beispieldaten', " with sample files");
    if (large) {
      enlarged = index;
      $('#viewer-title').textContent = name + ' · ' + (index + 1) + ' / ' + gallery.length;
      $('#viewer-caption').textContent = hint;
    } else {
      selected = index;
      $('#screen-caption').textContent = hint;
      tabs.forEach((tab, i) => tab.setAttribute('aria-pressed', String(i === index)));
    }
  }
  tabs.forEach((tab, i) => tab.addEventListener('click', () => showScreen(i)));
  function enlarge(index) {
    showScreen(index, true);
    viewer.showModal();
  }
  $('#zoom').addEventListener('click', () => enlarge(selected));
  $('#zoom-send').addEventListener('click', () => enlarge(5));
  $$('[data-dir]').forEach(button => button.addEventListener('click', () => {
    showScreen((viewer.open ? enlarged : selected) + Number(button.dataset.dir), viewer.open);
  }));
  function arrows(event) {
    if (!['ArrowLeft','ArrowRight'].includes(event.key)) return;
    event.preventDefault();
    showScreen((viewer.open ? enlarged : selected) + (event.key === 'ArrowLeft' ? -1 : 1), viewer.open);
    if (tabs.includes(event.target)) tabs[selected].focus();
  }
  viewer.addEventListener('keydown', arrows);
  $('#vorschau').addEventListener('keydown', arrows);

  // The import example is a state machine. It never requests device or file access.
  const demo = $('#demo');
  const missing = $('#missing');
  const run = $('#demo-run');
  const progress = $('progress', demo);
  const status = $('.demo-status');
  const rows = $$('.demo-files li');
  const roles = rows.map(row => $('small', row).textContent);
  let timer = null;
  let done = 0;
  let queue = [];
  function mark(row, state, message) {
    row.className = state;
    $('small', row).textContent = message;
  }
  function stopDemo() {
    clearInterval(timer);
    timer = null;
  }
  function resetDemo() {
    stopDemo();
    done = 0;
    rows.forEach((row, i) => mark(row, '', roles[i]));
    queue = rows.filter((_,i) => !missing.checked || i !== 2);
    if (missing.checked) mark(rows[2], 'warn', localize('Fassung fehlt', "Missing edit"));
    progress.max = queue.length;
    progress.value = 0;
    missing.disabled = false;
    run.disabled = false;
    status.classList.toggle('warn', missing.checked);
    status.textContent = missing.checked
      ? localize('Die AAE-Datei enthält nur die Änderungen. Behalte das Foto auf dem iPhone.', "The AAE file only contains editing instructions. Keep the photo on your iPhone.")
      : localize('Alle vier Dateien sind verfügbar. Starte die Testkopie oder simuliere eine fehlende Fassung.', "All four files are available. Start the test or simulate a missing edit.");
    run.textContent = localize('Testkopie starten', "Start test copy");
  }
  function step() {
    mark(queue[done], 'ok', localize('Geprüft', "Verified"));
    progress.value = ++done;
    if (done === queue.length) {
      stopDemo();
      status.classList.toggle('warn', missing.checked);
      status.textContent = missing.checked
        ? localize('3 Dateien geprüft. Die fertige Bearbeitung fehlt. Verschieben bleibt gesperrt.', "3 files verified. The edited file is missing, so moving is disabled.")
        : localize('Alle 4 Dateien wurden in der Demo geprüft. Beim Kopieren bleiben die Originale auf dem iPhone.', "All 4 sample files verified. Copying leaves the originals on your iPhone.");
      run.textContent = localize('Abgeschlossen', "Complete");
      run.disabled = true;
      missing.disabled = false;
    } else {
      mark(queue[done], 'current', localize('Prüfe …', "Verifying …"));
      status.textContent = done + localize(' von ', " of ") + queue.length + localize(' Dateien geprüft.', " files verified.");
    }
  }
  run.addEventListener('click', () => {
    if (timer !== null) {
      stopDemo();
      mark(queue[done], '', localize('Unterbrochen', "Paused"));
      run.textContent = localize('Fortsetzen', "Resume");
      status.textContent = localize('Beim Neustart prüft Lichtkaje vorhandene Kopien und beginnt die unterbrochene Datei von vorn.', "On restart, Lichtkaje checks existing copies and restarts the interrupted file from the beginning.");
      return;
    }
    missing.disabled = true;
    run.textContent = localize('Unterbrechen', "Pause");
    status.classList.remove('warn');
    status.textContent = done ? localize('Die geprüften Kopien bleiben erhalten.', "Verified copies are kept.") : localize('Die Demo kopiert und prüft jede Datei einzeln.', "The demo copies and checks each file separately.");
    mark(queue[done], 'current', localize('Prüfe …', "Verifying …"));
    timer = setInterval(step, 1050);
  });
  missing.addEventListener('change', resetDemo);
  $('#demo-reset').addEventListener('click', () => {
    missing.checked = false;
    resetDemo();
  });
  demo.addEventListener('close', stopDemo);
  $$('[data-demo]').forEach(button => button.addEventListener('click', () => {
    missing.checked = false;
    resetDemo();
    demo.showModal();
  }));

  const copy = $('#copy-hash');
  let copyTimer;
  if (copy) copy.addEventListener('click', async () => {
    const digest = $('#digest');
    const label = $('span', copy);
    clearTimeout(copyTimer);
    try {
      await navigator.clipboard.writeText(digest.textContent);
      label.textContent = localize('Prüfsumme kopiert', "Checksum copied");
    } catch {
      const selection = window.getSelection();
      selection.selectAllChildren(digest);
      label.textContent = localize('Prüfsumme markiert – bitte kopieren', "Checksum selected. Copy it now.");
    }
    copyTimer = setTimeout(() => { label.textContent = localize('Prüfsumme kopieren', "Copy checksum"); }, 3400);
  });
})();
