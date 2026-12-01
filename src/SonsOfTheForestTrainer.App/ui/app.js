'use strict';

// ── Petites aides ─────────────────────────────────────────────
const $ = s => document.querySelector(s);
function h(tag, props, ...kids) {
  const e = document.createElement(tag);
  for (const k in props || {}) {
    const v = props[k];
    if (v == null || v === false) continue;
    if (k.startsWith('on')) e.addEventListener(k.slice(2), v);
    else if (k === 'class') e.className = v;
    else if (k === 'html') e.innerHTML = v; // réservé aux icônes internes
    else if (k === 'style') e.style.cssText = v;
    else e.setAttribute(k, v === true ? '' : v);
  }
  for (const c of kids.flat()) if (c != null && c !== false) e.append(c.nodeType ? c : document.createTextNode(c));
  return e;
}
const svg = (d, extra = '') => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" ${extra}>${d}</svg>`;
const I = {
  home: svg('<path d="M4 20 12 4l8 16"/><path d="m9 20 3-6 3 6"/>'),
  player: svg('<circle cx="12" cy="7" r="3.5"/><path d="M5 20c.6-4.2 3.4-6.5 7-6.5s6.400 2.300 7 6.500"/>'),
  weapons: svg('<path d="M14 4c3 0 6 2 6 6l-4-1-9 11-3-3L15 8z"/>'),
  items: svg('<path d="M6 9h12l1 11H5z"/><path d="M9 9V7a3 3 0 0 1 6 0v2M9 14h6"/>'),
  build: svg('<path d="M3 11 12 4l9 7"/><path d="M5 10v10h14V10M5 15h14M10 10v10"/>'),
  world: svg('<circle cx="12" cy="12" r="4"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600 7 7M17 17l1.400 1.400M18.400 5.600 17 7M7 17l-1.400 1.400"/>'),
  ai: svg('<path d="M5 10c0-4 3-6.500 7-6.500s7 2.500 7 6.500c0 3-1.500 4.500-3 5.500V19H8v-3.500C6.500 14.500 5 13 5 10z"/><path d="M9 10.500h.01M15 10.500h.01M11 19v-2M13 19v-2" stroke-width="2.400"/>'),
  friends: svg('<circle cx="8.500" cy="8" r="3"/><circle cx="16.500" cy="9.500" r="2.500"/><path d="M3 19c.4-3.600 2.500-5.500 5.500-5.500S13.600 15.400 14 19M15.500 14.600c2.900-.3 5 1.400 5.500 4.400"/>'),
  vehicles: svg('<circle cx="12" cy="15" r="5.500"/><path d="M12 15V4M8 4h8"/><circle cx="12" cy="15" r="1" fill="currentColor"/>'),
  travel: svg('<path d="M12 21s6.500-6 6.500-11a6.500 6.500 0 0 0-13 0c0 5 6.500 11 6.500 11z"/><circle cx="12" cy="10" r="2.300"/>'),
  visual: svg('<path d="M2.500 12S6 5.500 12 5.500 21.500 12 21.500 12 18 18.500 12 18.500 2.500 12 2.500 12z"/><circle cx="12" cy="12" r="2.800"/>'),
  console: svg('<path d="m5 8 4 4-4 4M12 17h7"/>'),
  library: svg('<path d="M4 6.500h6l2 2.500h8v10H4z"/><path d="M4 12h16"/>'),
  settings: svg('<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2"/><circle cx="9" cy="17" r="2"/>'),
  star: svg('<path d="m12 4 2.400 5 5.600.8-4 3.900 1 5.500-5-2.600-5 2.600 1-5.500-4-3.900 5.600-.8z"/>'),
  starF: svg('<path fill="currentColor" d="m12 4 2.400 5 5.600.8-4 3.900 1 5.500-5-2.600-5 2.600 1-5.500-4-3.900 5.600-.8z"/>'),
  key: svg('<rect x="3" y="7" width="18" height="11" rx="2"/><path d="M7 14h10M7 10.500h.01M11 10.500h.01M15 10.500h.01"/>'),
  reset: svg('<path d="M5 12a7 7 0 1 0 2.300-5.200M5 4v4h4"/>'),
  heart: svg('<path d="M12 20S4 15 4 9.300A4.300 4.300 0 0 1 12 7a4.300 4.300 0 0 1 8 2.300C20 15 12 20 12 20z"/>'),
  back: svg('<path d="M9 7 4 12l5 5M4 12h11a5 5 0 0 1 0 10"/>', 'style="transform:translateY(-2px)"'),
  save: svg('<path d="M5 4h11l3 3v13H5z"/><path d="M8 4v5h7V4M8 20v-6h8v6"/>'),
  target: svg('<circle cx="12" cy="12" r="7"/><path d="M12 2v5M12 17v5M2 12h5M17 12h5"/>'),
  bolt: svg('<path d="M13 3 5 14h6l-1 7 8-11h-6z"/>'),
  ok: svg('<circle cx="12" cy="12" r="8.500"/><path d="m8.500 12 2.500 2.500 4.500-5"/>'),
  ring: svg('<circle cx="12" cy="12" r="8.500" stroke-dasharray="3 4"/>'),
  sun: svg('<circle cx="12" cy="12" r="4"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600 7 7M17 17l1.400 1.400M18.400 5.600 17 7M7 17l-1.400 1.400"/>'),
  rain: svg('<path d="M7 14a4 4 0 1 1 .6-7.900A5 5 0 0 1 17 8a3 3 0 0 1 0 6zM9 17l-1 3M13 17l-1 3M17 17l-1 3"/>'),
  storm: svg('<path d="M7 13a4 4 0 1 1 .6-7.900A5 5 0 0 1 17 7a3 3 0 0 1 0 6M12 11l-3 5h4l-2 5"/>'),
  cloud: svg('<path d="M7 18a4 4 0 1 1 .6-7.900A5 5 0 0 1 17 12a3 3 0 0 1 0 6z"/>'),
  spring: svg('<path d="M12 21V11M12 11c0-4-3-6-7-6 0 4 3 6 7 6zM12 14c0-3 2.500-5 6.500-5 0 3.500-2.500 5-6.500 5z"/>'),
  fall: svg('<path d="M6 20c8 0 13-5 13-15C9 5 5 10 6 20zM6 20 14 11"/>'),
  winter: svg('<path d="M12 3v18M4.200 7.500l15.600 9M19.800 7.500l-15.600 9M12 6l-2-2M12 6l2-2M12 18l-2 2M12 18l2 2"/>')
};

// ── État ──────────────────────────────────────────────────────
const S = {
  page: 'home', q: '', link: false, inWorld: false, host: true, mp: false, status: {}, hotkey: 'F8',
  features: null, actions: null, vals: {}, hotkeys: {}, tick: null,
  actors: [], players: [], places: [], cars: [], items: null, counts: {}, cmds: null, iconRev: 0, mapInfo: null, mapImg: null,
  opt: { restore: false, hudToasts: true, topmost: false, pause: false },
  ui: { favs: ['god', 'stamina', 'ammo', 'heal', 'tp.back'], profiles: [], marks: [], accent: 'ember', cmdFav: [], layers: { cannibal: true, creepy: true, animal: false, friend: true, place: true } }
};
const ROWS = {}; // id → ligne du catalogue
for (const p of CATALOG) for (const g of p.groups || []) for (const r of g.rows) { r.page = p.id; r.group = g.name; ROWS[r.id] = r; }
const norm = s => (s || '').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[’']/g, ' ');
const isActive = id => { const r = ROWS[id], v = S.vals[id]; return r && (r.t === 'toggle' ? v === true : r.t === 'slider' ? v != null && Math.abs(v - r.def) > 1e-4 : false); };
const label = r => ({ 'Kelvin': '', 'Virginia': '', 'Roue électrique': 'Roue électrique : ', 'Voiturette': 'Voiturette : ', 'Deltaplane': 'Deltaplane : ', 'Vision à travers les murs': 'Vision : ' }[r.group] || '') + r.n;
const fmt = (r, v) => r.auto != null && v <= r.auto ? 'auto' : r.pct ? Math.round(v * 100) + ' %' : (Number.isInteger(r.step) ? v.toFixed(0) : (+v.toFixed(2)).toString().replace('.', ',')) + (r.u || '');
const dist = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);

let saveT;
function saveUi() { clearTimeout(saveT); saveT = setTimeout(() => Bridge.hostSend('save', { ui: { ...S.ui, hotkeys: S.hotkeys, opt: S.opt } }), 300); }

function toast(msg, kind = '') {
  const t = h('div', { class: 'toast ' + kind }, msg);
  $('#toasts').append(t);
  while ($('#toasts').children.length > 4) $('#toasts').firstChild.remove();
  setTimeout(() => t.remove(), kind === 'error' ? 6000 : 3200);
}
function ask(title, text, yes = 'Continuer') {
  return new Promise(res => {
    const close = v => { m.remove(); document.removeEventListener('keydown', k, true); res(v); };
    const k = e => { if (e.key === 'Escape') { e.stopPropagation(); close(false); } };
    const b = h('button', { class: 'btn pri', onclick: () => close(true) }, yes);
    const m = h('div', { class: 'modal', onclick: e => e.target === m && close(false) },
      h('div', { class: 'box', role: 'dialog' }, h('h3', {}, title), text && h('p', {}, text),
        h('div', { class: 'end' }, h('button', { class: 'btn ghost', onclick: () => close(false) }, 'Annuler'), b)));
    document.body.append(m);
    document.addEventListener('keydown', k, true);
    b.focus();
  });
}

// ── Actions vers le jeu ───────────────────────────────────────
function needGame() {
  if (S.link && S.inWorld) return true;
  toast(S.link ? 'Charge d’abord une partie.' : 'Lance le jeu pour utiliser cette option.', 'info');
  return false;
}
function setVal(id, v) {
  S.vals[id] = v;
  if (S.link) Bridge.set(id, v);
  refresh(id);
}
const DONE = {
  'ai.kill': d => `${d.count} créature${d.count > 1 ? 's' : ''} éliminée${d.count > 1 ? 's' : ''}.`,
  'finishBlueprints': d => d.count ? `${d.count} plan${d.count > 1 ? 's' : ''} terminé${d.count > 1 ? 's' : ''}.` : 'Aucun plan dans ce rayon.',
  'cancelBlueprints': d => d.count ? `${d.count} plan${d.count > 1 ? 's' : ''} annulé${d.count > 1 ? 's' : ''}.` : 'Aucun plan dans ce rayon.',
  'trees.cut': d => `${d.count} arbre${d.count > 1 ? 's' : ''} coupé${d.count > 1 ? 's' : ''}.`,
  'pickups.clear': d => `${d.count} objet${d.count > 1 ? 's' : ''} retiré${d.count > 1 ? 's' : ''}.`,
  'ai.spawn': d => d.count ? `${d.count} apparu${d.count > 1 ? 's' : ''} devant toi.` : 'Le jeu n’a rien fait apparaître ici.',
  'strength': d => `Force au niveau ${d.level}.`,
  'items.addMany': d => d.ok ? `${d.ok} objet${d.ok > 1 ? 's' : ''} ajouté${d.ok > 1 ? 's' : ''}${d.full ? `, ${d.full} déjà au maximum` : ''}.` : 'Tu as déjà tout ce kit au maximum.',
  'items.collect': d => d.count ? `${d.count} objet${d.count > 1 ? 's' : ''} ramassé${d.count > 1 ? 's' : ''}.` : 'Rien à ramasser ici, ou sac plein.',
  'items.fillOwned': d => d.count ? `${d.count} objet${d.count > 1 ? 's' : ''} complété${d.count > 1 ? 's' : ''}.` : 'Tout était déjà au maximum.',
  'repair': d => d.count ? `${d.count} structure${d.count > 1 ? 's' : ''} réparée${d.count > 1 ? 's' : ''}.` : 'Rien à réparer ici.',
  'objects.break': d => `${d.count} objet${d.count > 1 ? 's' : ''} brisé${d.count > 1 ? 's' : ''}.`
};
async function act(id, args = {}, okMsg) {
  if (!needGame()) return null;
  const r = ROWS[id];
  if (r && r.ask && !await ask(r.n, r.ask, r.b)) return null;
  try {
    const d = await Bridge.act(id, args);
    const m = okMsg || (d && DONE[id] ? DONE[id](d) : r ? `${label(r)} : fait.` : 'Fait.');
    if (m) toast(m);
    return d ?? true;
  } catch (e) { toast(e.message, 'error'); return null; }
}
const SAVED = 'Sauvegardé dans l’emplacement « Sons Of The Forest Trainer ».';
const tp = (p, name) => act('tp', { x: p.x, z: p.z, ...(p.y != null ? { y: p.y } : {}) }, name ? `Arrivé : ${name}.` : 'Arrivé.');

// ── Lignes d’option ───────────────────────────────────────────
function available(r) {
  const set = r.t === 'action' || r.t === 'set' ? S.actions : S.features;
  return !set || set.has(r.id);
}
function rowEl(r) {
  const tags = [];
  if (r.host) tags.push(S.mp && !S.host ? h('span', { class: 'tag w', title: 'En multijoueur, seul l’hôte peut l’utiliser' }, 'hôte seulement') : null);
  if (r.warn) tags.push(h('span', { class: 'tag w', title: 'Reste enregistré dans ta sauvegarde' }, 'mémorisé'));
  const keyable = r.t === 'toggle' || r.t === 'action';
  const key = S.hotkeys[r.id];
  const mini = h('span', { class: 'mini' + (key || S.ui.favs.includes(r.id) ? ' keep' : '') },
    h('button', { class: 'fav' + (S.ui.favs.includes(r.id) ? ' on' : ''), title: 'Favori', 'aria-label': 'Favori', html: S.ui.favs.includes(r.id) ? I.starF : I.star, onclick: () => toggleFav(r.id) }),
    keyable && h('button', { class: 'key' + (key ? ' has' : ''), title: key ? 'Changer le raccourci' : 'Attribuer un raccourci', html: key ? null : I.key, onclick: e => recordKey(r, e.currentTarget) }, key || null));
  const el = h('div', { class: `row ${r.t}${available(r) ? '' : ' na'}`, 'data-row': r.id },
    h('div', {},
      h('div', { class: 'nm' }, h('span', {}, r.n), ...tags, mini),
      r.d && h('div', { class: 'ds' }, r.d)),
    h('div', { class: 'ctl' }, ctl(r)));
  if (!available(r)) el.title = 'Pas disponible dans cette version du jeu';
  sync(el, r);
  return el;
}
function ctl(r) {
  if (r.t === 'toggle') return h('button', { class: 'sw', role: 'switch', 'aria-label': r.n, onclick: () => setVal(r.id, !S.vals[r.id]) });
  if (r.t === 'action') return h('button', { class: 'btn sm' + (r.danger ? ' danger' : ''), onclick: () => act(r.id) }, r.b);
  if (r.t === 'set') return r.opts.map(([v, t]) => h('button', { class: 'btn sm' + (r.danger ? ' danger' : ''), onclick: () => act(r.id, { ...r.fixed, [r.arg]: v }, r.id === 'items.add' ? `${t} : dans ton inventaire.` : null) }, t));
  const inp = h('input', { type: 'range', min: r.min, max: r.max, step: r.step, 'aria-label': r.n,
    oninput: e => { S.vals[r.id] = +e.target.value; refresh(r.id); throttleSet(r.id); } });
  return h('div', { class: 'sl' }, inp, h('output', {}), h('button', { class: 'rst', title: 'Valeur d’origine', 'aria-label': 'Valeur d’origine', html: I.reset, onclick: () => setVal(r.id, r.def) }));
}
const thr = {};
function throttleSet(id) {
  if (thr[id]) return;
  thr[id] = setTimeout(() => { thr[id] = null; if (S.link) Bridge.set(id, S.vals[id]); }, 60);
}
function sync(el, r) {
  const v = S.vals[r.id];
  el.classList.toggle('live', isActive(r.id));
  if (r.t === 'toggle') {
    const s = el.querySelector('.sw');
    s.classList.toggle('on', v === true);
    s.setAttribute('aria-checked', v === true);
  } else if (r.t === 'slider') {
    const n = v ?? r.def, i = el.querySelector('input');
    i.value = n;
    i.style.setProperty('--p', ((n - r.min) / (r.max - r.min) * 100) + '%');
    el.querySelector('output').textContent = fmt(r, n);
    el.querySelector('.rst').classList.toggle('on', isActive(r.id));
  }
}
function refresh(id) {
  const r = ROWS[id];
  if (r) document.querySelectorAll(`[data-row="${CSS.escape(id)}"]`).forEach(el => sync(el, r));
  if (S.page === 'home' && !S.q) drawActive();
  drawNavCounts();
}
function toggleFav(id) {
  const i = S.ui.favs.indexOf(id);
  i < 0 ? S.ui.favs.push(id) : S.ui.favs.splice(i, 1);
  saveUi(); render(true);
}

// ── Raccourcis ────────────────────────────────────────────────
const CODE = { Insert: 'Insert', Delete: 'Delete', Home: 'Home', End: 'End', PageUp: 'PageUp', PageDown: 'PageDown', Space: 'Space', Tab: 'Tab', CapsLock: 'CapsLock', Pause: 'Pause', ScrollLock: 'ScrollLock',
  ArrowUp: 'UpArrow', ArrowDown: 'DownArrow', ArrowLeft: 'LeftArrow', ArrowRight: 'RightArrow', Backquote: 'BackQuote', Minus: 'Minus', Equal: 'Equals', BracketLeft: 'LeftBracket', BracketRight: 'RightBracket',
  Semicolon: 'Semicolon', Quote: 'Quote', Comma: 'Comma', Period: 'Period', Slash: 'Slash', Backslash: 'Backslash', NumpadAdd: 'KeypadPlus', NumpadSubtract: 'KeypadMinus', NumpadMultiply: 'KeypadMultiply', NumpadDivide: 'KeypadDivide', NumpadEnter: 'KeypadEnter', NumpadDecimal: 'KeypadPeriod' };
function unityKey(e) {
  const c = e.code; let m;
  if ((m = /^Key([A-Z])$/.exec(c))) return m[1];
  if ((m = /^Digit(\d)$/.exec(c))) return 'Alpha' + m[1];
  if ((m = /^Numpad(\d)$/.exec(c))) return 'Keypad' + m[1];
  if (/^F\d{1,2}$/.test(c)) return c;
  return CODE[c] || null;
}
let recording;
function capture(btn, done) {
  if (recording) recording();
  const old = btn.innerHTML;
  btn.classList.add('rec'); btn.textContent = 'Appuie…';
  const stop = () => { document.removeEventListener('keydown', k, true); recording = null; btn.classList.remove('rec'); btn.innerHTML = old; };
  const k = e => {
    e.preventDefault(); e.stopPropagation();
    if (e.code === 'Escape') return stop();
    if (e.code === 'Backspace') { stop(); return done(null); }
    const u = unityKey(e);
    if (!u) return;
    const s = (e.ctrlKey ? 'Ctrl+' : '') + (e.altKey ? 'Alt+' : '') + (e.shiftKey ? 'Shift+' : '') + u;
    stop(); done(s);
  };
  recording = stop;
  document.addEventListener('keydown', k, true);
}
function recordKey(r, btn) {
  capture(btn, s => {
    if (s === S.hotkey) return toast('Cette touche ouvre déjà le trainer.', 'error');
    if (s) for (const k in S.hotkeys) if (S.hotkeys[k] === s) delete S.hotkeys[k];
    if (s) { S.hotkeys[r.id] = s; toast(`${label(r)} : ${s}`); } else delete S.hotkeys[r.id];
    pushHotkeys(); saveUi(); render(true);
  });
}
function pushOptions() { if (S.link) Bridge.raw({ t: 'options', map: { restore: S.opt.restore, hudToasts: S.opt.hudToasts, pause: S.opt.pause } }); }
function pushHotkeys() { if (S.link) Bridge.raw({ t: 'hotkeys', map: S.hotkeys }); }

// ── Instrument (cadran) ───────────────────────────────────────
const SEASON = ['Printemps', 'Été', 'Automne', 'Hiver'];
const pol = (r, a) => [100 + r * Math.sin(a * Math.PI / 180), 100 - r * Math.cos(a * Math.PI / 180)];
function arc(r, a0, a1) {
  if (a1 - a0 < 0.4) a1 = a0 + 0.4;
  const [x0, y0] = pol(r, a0), [x1, y1] = pol(r, a1);
  return `M${x0.toFixed(2)} ${y0.toFixed(2)}A${r} ${r} 0 ${a1 - a0 > 180 ? 1 : 0} 1 ${x1.toFixed(2)} ${y1.toFixed(2)}`;
}
function drawDial() {
  const k = S.tick, on = S.link && S.inWorld && k;
  const v = on ? k : { hp: 0, st: 0, food: 0, water: 0, rest: 0, hour: 12, yaw: 0, day: 0, season: 0 };
  // 24 h sur l’anneau extérieur, minuit en bas.
  const sunA = (v.hour / 24) * 360 + 180;
  let ticks = '';
  for (let i = 0; i < 24; i++) {
    const big = i % 6 === 0, a = i * 15 + 180, [x0, y0] = pol(95, a), [x1, y1] = pol(big ? 87 : 91, a);
    ticks += `<path d="M${x0} ${y0}L${x1} ${y1}" stroke="${big ? '#9aa69c' : '#33423a'}" stroke-width="${big ? 2 : 1.2}"/>`;
  }
  const seg = (a0, val, col) => `<path d="${arc(74, a0, a0 + 78)}" stroke="#1d2823" stroke-width="7" fill="none" stroke-linecap="round"/>` +
    (on ? `<path d="${arc(74, a0, a0 + Math.max(0.5, 78 * val))}" stroke="${col}" stroke-width="7" fill="none" stroke-linecap="round"/>` : '');
  const [sx, sy] = pol(95, sunA), night = v.hour < 6 || v.hour > 20;
  let compass = '';
  for (const [t, a] of [['N', 0], ['E', 90], ['S', 180], ['O', 270]]) {
    const [x, y] = pol(50, a - v.yaw);
    compass += `<text x="${x}" y="${y + 4.500}" text-anchor="middle" font-size="13" font-weight="600" fill="${t === 'N' ? 'var(--accent)' : '#66736a'}">${t}</text>`;
  }
  $('#dial').innerHTML = `<svg viewBox="0 0 200 200" class="${on ? '' : 'off'}" role="img" aria-label="Instruments">
    <path d="${arc(95, 90, 270)}" stroke="#16203a" stroke-width="5" fill="none"/><path d="${arc(95, 270, 449)}" stroke="#4a3a22" stroke-width="5" fill="none"/>
    ${ticks}${on ? `<circle cx="${sx}" cy="${sy}" r="6.500" fill="${night ? '#c9d6ff' : '#f2c25b'}" stroke="#0d1210" stroke-width="3"/>` : ''}
    ${seg(6, v.hp, '#ff5d52')}${seg(96, v.st, '#a3d672')}${seg(186, v.water, '#6fd0e3')}${seg(276, v.food, '#f2c25b')}
    ${compass}<path d="M100 30l4.500 7h-9z" fill="var(--accent)"/>
    <text x="100" y="${on ? 106 : 108}" text-anchor="middle" font-size="${on ? 34 : 22}" font-weight="600" fill="#e9ece4">${on ? Math.round(v.hp * 100) : 'SOTF'}</text>
    ${on ? '<text x="100" y="122" text-anchor="middle" font-size="12" fill="#9aa69c">santé</text>' : ''}</svg>
    <div class="sub">${on ? `<b>Jour ${v.day}</b>, ${hhmm(v.hour)}, ${SEASON[v.season] || ''}<br>X ${Math.round(v.x)}  Y ${Math.round(v.y)}  Z ${Math.round(v.z)}` : 'Sons Of The Forest Trainer'}</div>`;
}
const hhmm = x => { const m = Math.floor(x * 60 + 0.001); return String(Math.floor(m / 60) % 24).padStart(2, '0') + ':' + String(m % 60).padStart(2, '0'); };

// ── Navigation ────────────────────────────────────────────────
function drawNav() {
  const n = $('#nav');
  n.replaceChildren(...[{ id: 'home', name: 'Accueil', icon: 'home' }, ...CATALOG].flatMap(p => [
    p.id === 'console' ? h('hr') : null,
    h('button', { class: p.id === S.page && !S.q ? 'on' : '', 'data-p': p.id, onclick: () => go(p.id) }, h('span', { html: I[p.icon] }), p.name, h('span', { class: 'n' }))
  ].filter(Boolean)));
  drawNavCounts();
}
function drawNavCounts() {
  const c = {};
  for (const id in S.vals) if (isActive(id) && !ROWS[id].quiet) c[ROWS[id].page] = (c[ROWS[id].page] || 0) + 1;
  document.querySelectorAll('#nav button').forEach(b => b.querySelector('.n').textContent = c[b.dataset.p] || '');
}
function go(p) { S.page = p; S.q = ''; $('#q').value = ''; drawNav(); render(); }
function drawLink() {
  const l = $('#link'), st = S.status;
  let c = '', t = 'Jeu fermé';
  if (S.link && S.inWorld) { c = 'ok'; t = S.mp ? (S.host ? 'En partie, hôte' : 'En partie, invité') : 'En partie'; }
  else if (S.link) { c = 'wait'; t = 'Au menu du jeu'; }
  else if (st.running) { c = 'wait'; t = st.mod === 'ok' ? 'Le jeu démarre…' : 'Mod non installé'; }
  l.className = 'link ' + c;
  l.lastChild.textContent = t;
}
$('#link').onclick = () => go('home');

// ── Pages ─────────────────────────────────────────────────────
const groupEl = (g, ...extra) => h('div', { class: 'group' }, h('h2', {}, g.name), g.rows.map(rowEl), extra);
const headEl = (p, ...end) => h('div', { class: 'head' }, h('h1', {}, p.name), p.lead && h('p', {}, p.lead), end.length ? h('div', { class: 'end' }, end) : null);
let cleanup = [];

function render(keep) {
  const pg = $('#page'), top = pg.scrollTop;
  cleanup.forEach(f => f()); cleanup = [];
  if (S.q) pg.replaceChildren(...searchPage());
  else if (S.page === 'home') pg.replaceChildren(...homePage());
  else {
    const p = CATALOG.find(x => x.id === S.page);
    const custom = { friends: friendsPage, items: itemsPage, world: worldPage, travel: travelPage, console: consolePage, library: libraryPage, settings: settingsPage }[p.id];
    pg.replaceChildren(...(custom ? custom(p) : [headEl(p), h('div', { class: 'cols' }, p.groups.map(g => groupEl(g)), p.extra ? [spawnGroup(), eventGroup(), difficultyGroup()] : null)]));
  }
  if (S.page === 'home' && !S.q) drawActive();
  pg.scrollTop = keep ? top : 0;
}

function searchPage() {
  const q = norm(S.q).split(/\s+/).filter(Boolean);
  const hit = Object.values(ROWS).filter(r => { const t = norm([r.n, r.d, r.k, r.group, CATALOG.find(p => p.id === r.page).name].join(' ')); return q.every(w => t.includes(w)); });
  const out = [headEl({ name: hit.length ? `${hit.length} résultat${hit.length > 1 ? 's' : ''}` : 'Aucun résultat', lead: hit.length ? '' : 'Essaie un mot plus court.' })];
  if (hit.length) out.push(h('div', { class: 'cols' }, CATALOG.map(p => { const l = hit.filter(r => r.page === p.id); return l.length ? groupEl({ name: p.name, rows: l }) : null; })));
  const its = (S.items || []).filter(i => q.every(w => norm(i.name + ' ' + i.key).includes(w))).slice(0, 12);
  if (its.length) out.push(h('div', { class: 'group' }, h('h2', {}, 'Objets'), h('div', { class: 'grid', style: 'padding:0 16px 16px' }, its.map(i => itemEl(i, () => { const keep = i; itemTab = 'cat'; go('items'); selItem = keep; render(); })))));
  return out;
}

// Accueil
function homePage() {
  const st = S.status, modOk = (st.mod === 'ok' && st.redloader) || S.link, run = st.running || S.link, inW = S.link && S.inWorld;
  const cur = !modOk ? 0 : !run ? 1 : !inW ? 2 : 3;
  const step = (i, ok, b, s) => h('div', { class: 's' + (ok ? ' ok' : cur === i ? ' cur' : '') }, h('span', { html: ok ? I.ok : I.ring, style: 'grid-row:span 2' }), h('b', {}, b), h('small', {}, s));
  const goBtn = [
    !st.game ? h('button', { class: 'btn pri', onclick: pickGame }, 'Trouver le jeu') : !st.redloader ? h('button', { class: 'btn pri', disabled: st.running, onclick: e => installRed(e.currentTarget) }, 'Installer RedLoader') : h('button', { class: 'btn pri', disabled: st.running, onclick: install }, st.mod === 'outdated' ? 'Mettre à jour' : 'Installer le mod'),
    h('button', { class: 'btn pri', onclick: launch }, 'Lancer le jeu'),
    h('span', { class: 'ds', style: 'color:var(--mute)' }, 'Charge une partie'),
    h('span', { style: 'color:var(--moss);font-weight:600' }, 'Tout est prêt')
  ][cur];
  const modTxt = !st.game ? 'Jeu introuvable' : !st.redloader ? 'RedLoader manquant' : st.mod === 'outdated' ? 'Mise à jour disponible' : modOk ? 'Installé' : 'À installer';
  const quick = [['heal', 'heart', 'Me soigner'], ['tp.back', 'back', 'Revenir en arrière'], ['tp.look', 'target', 'Aller où je regarde'], ['kelvin.here', 'friends', 'Appeler Kelvin'], ['save', 'save', 'Sauvegarder'], ['ai.kill', 'bolt', 'Tuer autour de moi']];
  const favs = S.ui.favs.map(id => ROWS[id]).filter(Boolean);
  const nm = h('input', { class: 'field', placeholder: 'Nom du profil', maxlength: 32, style: 'width:100%' });
  const saveProf = () => {
    const v = {}; for (const id in S.vals) if (isActive(id)) v[id] = S.vals[id];
    if (!Object.keys(v).length) return toast('Aucune option active à enregistrer.', 'info');
    S.ui.profiles.push({ id: 'u' + Date.now(), name: nm.value.trim() || 'Mon profil', d: `${Object.keys(v).length} réglages`, v, mine: true });
    saveUi(); render(true); toast('Profil enregistré.');
  };
  return [
    h('div', { class: 'steps' },
      step(0, modOk, 'Mod', modTxt), step(1, run, 'Jeu', run ? 'Lancé' : 'Fermé'), step(2, inW, 'Partie', inW ? (S.mp ? 'Multijoueur' : 'Chargée') : 'Aucune'),
      h('div', { class: 'go' }, goBtn)),
    h('div', { class: 'quick' }, quick.map(([id, ic, t]) => h('button', { onclick: () => act(id, id === 'ai.kill' ? { radius: 40 } : {}, id === 'save' ? SAVED : null) }, h('span', { html: I[ic] }), t))),
    h('div', { class: 'cols' },
      h('div', { class: 'group' }, h('h2', {}, 'Favoris'), favs.length ? favs.map(r => rowEl({ ...r, n: label(r) })) : h('div', { class: 'empty' }, 'Clique sur l’étoile d’une option pour l’épingler ici.')),
      h('div', { class: 'group', id: 'active' }),
      h('div', { class: 'group' }, h('h2', {}, 'Profils'),
        [...PROFILES, ...S.ui.profiles].map(p => h('div', { class: 'prof' }, h('b', { style: 'font-weight:500' }, p.name),
          h('span', { style: 'grid-row:span 2;display:flex;gap:6px' },
            p.mine && h('button', { class: 'btn sm ghost danger', title: 'Supprimer', onclick: async () => { if (await ask(`Supprimer « ${p.name} » ?`, '', 'Supprimer')) { S.ui.profiles = S.ui.profiles.filter(x => x !== p); saveUi(); render(true); } } }, 'Retirer'),
            h('button', { class: 'btn sm', onclick: () => applyProfile(p) }, 'Appliquer')),
          h('small', {}, p.d))),
        h('div', { style: 'display:grid;grid-template-columns:1fr auto;gap:8px;padding:12px 16px 16px;border-top:1px solid rgba(37,49,43,.6)' }, nm, h('button', { class: 'btn', onclick: saveProf }, 'Enregistrer l’actuel'))))
  ];
}
function drawActive() {
  const box = $('#active');
  if (!box) return;
  const ids = Object.keys(S.vals).filter(id => isActive(id) && !ROWS[id].quiet);
  box.replaceChildren(
    h('h2', {}, `En cours${ids.length ? ` (${ids.length})` : ''}`, ids.length ? h('button', { class: 'btn sm ghost end', onclick: resetAll }, 'Tout couper') : null),
    ids.length ? h('div', { class: 'chips' }, ids.map(id => { const r = ROWS[id]; return h('button', { class: 'chip', title: 'Couper', onclick: () => setVal(id, r.t === 'toggle' ? false : r.def) }, label(r), r.t === 'slider' && h('b', {}, fmt(r, S.vals[id])), h('span', {}, '×')); }))
      : h('div', { class: 'empty' }, 'Rien d’actif. Le jeu est dans son état normal.'));
}
function resetAll() {
  for (const id in S.vals) if (isActive(id)) S.vals[id] = ROWS[id].t === 'toggle' ? false : ROWS[id].def;
  if (S.link) Bridge.raw({ t: 'resetAll' });
  render(true); drawNavCounts(); drawActive();
  toast('Tout est coupé.');
}
function applyProfile(p) {
  for (const id in S.vals) if (isActive(id) && !(id in p.v)) setVal(id, ROWS[id].t === 'toggle' ? false : ROWS[id].def);
  for (const id in p.v) if (ROWS[id]) setVal(id, p.v[id]);
  toast(`Profil « ${p.name} » appliqué.`);
}
async function install() { try { S.status = await Bridge.host('install'); toast('Mod installé. Tu peux lancer le jeu.'); drawLink(); render(true); } catch (e) { toast(e.message, 'error'); } }
async function installRed(btn) {
  const old = S.status.redOld, verb = old ? 'Mettre à jour' : 'Installer';
  if (!await ask(`${verb} RedLoader ?`, 'C’est le chargeur de mods de Sons of the Forest. Le fichier (37 Mo) vient de sa page officielle sur GitHub et son empreinte est vérifiée.', verb)) return;
  btn.disabled = true; S.redBtn = btn;
  try {
    S.status = await Bridge.host('redloader');
    if (['missing', 'outdated'].includes(S.status.mod)) S.status = await Bridge.host('install');
    toast(`RedLoader est ${old ? 'à jour' : 'installé'}. Le premier lancement du jeu prendra 1 à 3 minutes.`);
  } catch (e) { toast(e.message, 'error'); }
  S.redBtn = null; drawLink(); render(true);
}
async function launch() { try { await Bridge.host('launch'); toast('Steam lance le jeu…', 'info'); } catch (e) { toast(e.message, 'error'); } }
async function pickGame() { try { const s = await Bridge.host('pickGame'); if (s) { S.status = s; render(true); } } catch (e) { toast(e.message, 'error'); } }

// Objets
let itemTab = 'cat', selItem = null, itemCat = 'all', itemQ = '', qty = 10;
function catOf(i) {
  const t = i.type;
  if (/^(Note|Notes|Schéma|Brochure|Pamphlet|Annonce|Signe de culte|Couverture|Corporate|Puffton|Sauvetage|Univers|Le Royaume|MrPuffton|Mrs Puffton)/.test(i.name)) return 'docs';
  if (/^Graine|Tête d/.test(i.name)) return 'mat';
  if (t & 32 || t & 64) return 'ammo';
  if (t & (4096 | 512 | 32768)) return 'weapon';
  if (t & 8) return 'food';
  if (t & (2 | 16384)) return 'wear';
  if (t & 4) return 'mat';
  if (t & (1 | 8192)) return 'tool';
  return 'other';
}
function iconEl(i, cls) {
  const ph = () => h('span', { class: 'ph' }, (i.name || '?')[0]);
  if (!i.icon) return ph();
  const im = h('img', { src: `https://sotf.cache/icons/${i.id}.png?r=${S.iconRev}`, alt: '', loading: 'lazy', class: cls });
  im.onerror = () => im.replaceWith(ph());
  return im;
}
function itemEl(i, onclick) {
  const c = S.counts[i.id];
  return h('button', { class: 'it' + (selItem && selItem.id === i.id ? ' sel' : ''), title: `${i.name} (n° ${i.id})`, onclick, ondblclick: () => addItem(i) },
    c ? h('span', { class: 'ct' }, '×' + c) : null, h('span', { class: 'ic' }, iconEl(i)), h('span', { class: 'tt' }, i.name, i.sub ? h('small', {}, i.sub) : null));
}
async function addItem(i, n = qty) {
  const d = await act('items.add', { id: i.id, n }, ' ');
  if (d) { $('#toasts').lastChild.textContent = `+${d.added} ${i.name} (total ${d.total})`; S.counts[i.id] = d.total; drawGrid(); }
}
let drawGrid = () => {};
function itemsPage(p) {
  loadItems();
  const grid = h('div', { class: 'grid' }), side = h('div', { class: 'side' });
  const q = h('input', { class: 'field', placeholder: 'Nom ou numéro', value: itemQ, style: 'flex:1;min-width:150px', oninput: e => { itemQ = e.target.value; drawGrid(); } });
  const qi = h('input', { type: 'number', min: 1, max: 9999, value: qty, 'aria-label': 'Quantité', oninput: e => qty = Math.max(1, +e.target.value || 1) });
  const bump = d => { qty = Math.max(1, qty + d); qi.value = qty; };
  const tabs = h('div', { class: 'tabs' }, ITEM_CATS.map(([id, t]) => h('button', { 'data-c': id, onclick: () => { itemCat = id; drawGrid(); } }, t)));
  drawGrid = () => {
    tabs.querySelectorAll('button').forEach(b => b.classList.toggle('on', b.dataset.c === itemCat));
    const w = norm(itemQ).split(/\s+/).filter(Boolean);
    const l = (S.items || []).filter(i => (itemCat === 'all' || catOf(i) === itemCat) && w.every(x => norm(i.name + ' ' + i.key + ' ' + i.id).includes(x)));
    grid.replaceChildren(...l.map(i => itemEl(i, () => { selItem = i; grid.querySelectorAll('.sel').forEach(x => x.classList.remove('sel')); drawGrid(); drawSide(); })));
    if (!S.items) grid.replaceChildren(h('div', { class: 'empty', style: 'grid-column:1/-1;padding:30px 0' }, S.link ? 'Chargement des objets…' : 'La liste apparaît dès que le jeu est lancé une première fois.'));
    else if (!l.length) grid.replaceChildren(h('div', { class: 'empty', style: 'grid-column:1/-1;padding:30px 0' }, 'Aucun objet ne correspond.'));
  };
  const drawSide = () => {
    const i = selItem;
    if (!i) return side.replaceChildren(h('div', { class: 'big', html: I.items, style: 'color:var(--line2)' }), h('p', { class: 'meta' }, 'Choisis un objet. Un double-clic l’ajoute directement.'));
    side.replaceChildren(
      h('div', { class: 'big' }, iconEl(i)), h('div', {}, h('h3', {}, i.name), h('div', { class: 'meta' }, i.sub ? i.sub + '. ' : '', `N° ${i.id}, ${i.max > 0 ? `maximum ${i.max}` : 'sans limite'}`)),
      h('button', { class: 'btn pri', onclick: () => addItem(i) }, 'Ajouter à l’inventaire'),
      h('div', { class: 'two' },
        h('button', { class: 'btn sm', onclick: () => act('items.equip', { id: i.id }, `${i.name} en main.`) }, 'Équiper'),
        h('button', { class: 'btn sm', onclick: () => act('items.spawn', { id: i.id, n: Math.min(qty, 50) }, 'Posé devant toi.') }, 'Poser au sol'),
        h('button', { class: 'btn sm', onclick: () => findItem(i) }, 'Trouver'),
        h('button', { class: 'btn sm danger', onclick: async () => { const d = await act('items.remove', { id: i.id, n: qty }, `Retiré : ${i.name}.`); if (d) { S.counts[i.id] = d.total; drawGrid(); } } }, 'Retirer')),
      h('button', { class: 'btn sm ghost', onclick: async () => { if (await act('esp.setItem', { id: i.id }, `Vision : ${i.name}.`)) setVal('esp.item', true); } }, 'Voir à travers les murs'));
  };
  drawGrid(); drawSide();
  const seg = h('div', { class: 'tabs' }, [['cat', 'Catalogue'], ['kits', 'Kits'], ['opts', 'Options']].map(([id, t]) => h('button', { class: itemTab === id ? 'on' : '', onclick: () => { itemTab = id; render(); } }, t)));
  const top = headEl(p, seg);
  if (itemTab === 'opts') return [top, h('div', { class: 'cols' }, p.groups.map(g => groupEl(g)))];
  if (itemTab === 'kits') return [top, h('div', { class: 'kits' }, KITS.map(k => h('button', { onclick: () => act('items.addMany', { list: k.items.map(([id, n]) => ({ id, n })) }).then(loadCounts) },
    h('span', { class: 'ks' }, k.items.slice(0, 5).map(([id]) => { const i = (S.items || []).find(x => x.id === id); return i ? iconEl(i) : null; })), h('b', {}, k.name), h('small', {}, k.d))))];
  return [
    top,
    h('div', { class: 'bar' }, q, h('div', { class: 'qty' }, h('button', { onclick: () => bump(-1), 'aria-label': 'Moins' }, '−'), qi, h('button', { onclick: () => bump(1), 'aria-label': 'Plus' }, '+')), tabs),
    h('div', { class: 'itemwrap' }, grid, h('div', { class: 'sidecol' }, side,
      h('div', { class: 'stackbtns' },
        h('button', { class: 'btn sm', onclick: () => act('items.fillOwned').then(loadCounts) }, 'Remplir ce que j’ai'),
        h('button', { class: 'btn sm', onclick: async () => { if (await ask('Ajouter tous les objets ?', 'Ton inventaire sera rempli avec tout ce que le jeu contient.', 'Tout ajouter')) act('items.addAll', {}, 'Tous les objets ajoutés.').then(loadCounts); } }, 'Tout ajouter'),
        h('button', { class: 'btn sm danger', onclick: async () => { if (await ask('Vider l’inventaire ?', 'Tous tes objets seront supprimés.', 'Tout vider')) act('items.removeAll', {}, 'Inventaire vidé.').then(loadCounts); } }, 'Tout vider'))))
  ];
}
async function loadItems() {
  if (!S.link) return;
  try {
    const l = await Bridge.act('items.list');
    const seen = {}; l.forEach(i => seen[i.name] = (seen[i.name] || 0) + 1);
    S.items = l.filter(i => i.name && i.name !== '?').map(i => ({ ...i, sub: seen[i.name] > 1 ? i.key.replace(/([a-z])([A-Z])/g, '$1 $2') : '' }))
      .map(i => i.name === '???' ? { ...i, name: 'Fragment d’artefact ' + (/([A-Z])$/.exec(i.key) || ['', ''])[1], sub: '', type: 1 } : i).sort((a, b) => (catOf(a) === 'docs') - (catOf(b) === 'docs') || a.name.localeCompare(b.name, 'fr'));
    try { localStorage.items = JSON.stringify(S.items); } catch { /* plein */ }
    drawGrid();
  } catch { /* base pas encore prête */ }
  loadCounts();
}
async function loadCounts() {
  if (!S.link || !S.inWorld) return;
  try { S.counts = await Bridge.act('items.counts'); drawGrid(); } catch { /* sans gravité */ }
}
async function findItem(i) {
  const d = await act('items.find', { id: i.id }, ' ');
  if (!d) return;
  $('#toasts').lastChild.remove();
  if (!d.count) return toast(`Aucun « ${i.name} » trouvé dans le monde.`, 'info');
  found = { name: i.name, list: d.list };
  placeTab = 'found'; go('travel');
  toast(`${d.count} trouvé${d.count > 1 ? 's' : ''}.`);
}

// Monde
function worldPage(p) {
  const band = h('div', { class: 'band' }), cur = h('div', { class: 'cur' }, h('b', {}));
  band.append(cur);
  let drag = false, hour = S.tick ? S.tick.hour : 12;
  const show = x => { cur.style.left = (x / 24 * 100) + '%'; cur.classList.toggle('flip', x > 20); cur.firstChild.textContent = hhmm(x); };
  const at = e => { const r = band.getBoundingClientRect(); return Math.max(0, Math.min(23.98, (e.clientX - r.left) / r.width * 24)); };
  band.onpointerdown = e => { drag = true; band.setPointerCapture(e.pointerId); show(hour = at(e)); };
  band.onpointermove = e => { if (drag) show(hour = at(e)); };
  band.onpointerup = () => { drag = false; act('time.set', { h: hour }, `Il est ${hhmm(hour)}.`); };
  show(hour);
  const f = () => { if (!drag && S.tick) show(S.tick.hour); };
  tickFns.add(f); cleanup.push(() => tickFns.delete(f));
  const day = h('input', { class: 'field', type: 'number', min: 1, value: S.tick ? S.tick.day : 1, style: 'width:80px' });
  const pick = (list, on, fn) => h('div', { class: 'pick' }, list.map(([id, t, ic]) => h('button', { class: on === id ? 'on' : '', onclick: e => { fn(id, t); e.currentTarget.parentNode.querySelectorAll('button').forEach(b => b.classList.toggle('on', b === e.currentTarget)); } }, h('span', { html: I[ic] }), t)));
  return [
    headEl(p, h('button', { class: 'btn sm', onclick: () => act('save', {}, SAVED) }, 'Sauvegarder la partie')),
    h('div', { class: 'sky' }, band, h('div', { class: 'ctl' },
      [[6, 'Aube'], [12, 'Midi'], [19, 'Soir'], [0, 'Minuit']].map(([x, t]) => h('button', { class: 'btn sm', onclick: () => { show(hour = x); act('time.set', { h: x }, `${t}.`); } }, t)),
      h('button', { class: 'btn sm', onclick: () => act('time.morning', {}, 'Bon matin.') }, 'Passer au matin'),
      h('span', { style: 'flex:1' }), h('span', { style: 'color:var(--mute)' }, 'Jour'), day, h('button', { class: 'btn sm', onclick: () => act('time.day', { day: +day.value }, `Jour ${day.value}.`) }, 'Changer'))),
    h('div', { class: 'cols' },
      h('div', { class: 'group' }, h('h2', {}, 'Saison'), pick([[0, 'Printemps', 'spring'], [1, 'Été', 'sun'], [2, 'Automne', 'fall'], [3, 'Hiver', 'winter']], S.tick ? S.tick.season : -1, (s, t) => act('season', { s }, `${t}.`))),
      h('div', { class: 'group' }, h('h2', {}, 'Météo'), pick([['clear', 'Dégagé', 'sun'], ['cloud', 'Nuageux', 'cloud'], ['light', 'Pluie fine', 'rain'], ['heavy', 'Orage', 'storm']], '', (w, t) => act('weather', { w }, `${t}.`))),
      p.groups.map(g => groupEl(g)), propGroup())
  ];
}

// Créatures : apparition
let spawnSel = null, spawnList = null;
function spawnGroup() {
  const body = h('div', { style: 'padding:0 16px 16px;display:grid;gap:10px' });
  const n = h('input', { class: 'field', type: 'number', min: 1, max: 30, value: 1, style: 'width:70px', 'aria-label': 'Nombre' });
  const sel = h('select', { class: 'field', style: 'flex:1', 'aria-label': 'Créature', onchange: e => spawnSel = e.target.value });
  const fill = () => {
    const K = { cannibal: 'Cannibales', creepy: 'Mutants', animal: 'Animaux', friend: 'Compagnons', other: 'Autres' };
    sel.replaceChildren(...Object.keys(K).map(k => { const l = (spawnList || []).filter(x => x.kind === k); return l.length ? h('optgroup', { label: K[k] }, l.map(x => h('option', { value: x.id, selected: String(x.id) === spawnSel }, x.label || x.name))) : null; }).filter(Boolean));
    if (!spawnList) sel.append(h('option', {}, 'Charge une partie'));
    spawnSel = sel.value;
  };
  fill();
  if (S.link && S.inWorld && !spawnList) Bridge.act('ai.types').then(l => { spawnList = l; fill(); }).catch(() => {});
  body.append(h('div', { style: 'display:flex;gap:8px' }, sel, n), h('button', { class: 'btn pri', style: 'justify-content:center', onclick: () => spawnSel && act('ai.spawn', { id: +spawnSel, n: +n.value || 1 }) }, 'Faire apparaître devant moi'));
  return h('div', { class: 'group' }, h('h2', {}, 'Apparition'), body);
}

// Créatures : événements
let events = null;
function eventGroup() {
  const sel = h('select', { class: 'field', style: 'flex:1', 'aria-label': 'Événement' });
  const fill = () => sel.replaceChildren(...(events || ['Charge une partie']).map(e => h('option', { value: e }, e)));
  fill();
  if (S.link && S.inWorld && !events) Bridge.act('event.list').then(l => { events = [...new Set(l)].sort(); fill(); }).catch(() => {});
  return h('div', { class: 'group' }, h('h2', {}, 'Attaque sur commande'), h('div', { style: 'padding:0 16px 16px;display:flex;gap:8px' }, sel,
    h('button', { class: 'btn', onclick: () => events && act('event.run', { e: sel.value }, `« ${sel.value} » est en route.`) }, 'Lancer')));
}

// Monde : décor
const PROPS = { StorageCrateA: 'Caisse de rangement A', StorageCrateB: 'Caisse de rangement B', WoodenCrate: 'Caisse en bois', SuitCaseA: 'Valise A', SuitCaseB: 'Valise B', WeaponCaseBlack: 'Mallette d’armes noire', WeaponCaseBlue: 'Mallette d’armes bleue', WeaponCaseGreen: 'Mallette d’armes verte', WeaponCaseOrange: 'Mallette d’armes orange', BackpackFinal: 'Sac à dos', Radio: 'Radio', PropaneBurner: 'Réchaud', ElectricFence: 'Clôture électrique', IsoTub: 'Caisson d’isolement', LifeVest: 'Gilet de sauvetage', PoolToyA: 'Bouée A', PoolToyB: 'Bouée B', PoolToyC: 'Bouée C', PoolToyD: 'Bouée D', Mushrooms: 'Champignons', TurtleEgg: 'Œuf de tortue', Solafite: 'Solafite', Frog: 'Grenouille', GoldenArmourPosed: 'Armure antique exposée', LightningStrike: 'Coup de foudre' };
function propGroup() {
  const sel = h('select', { class: 'field', style: 'flex:1', 'aria-label': 'Objet de décor' }, Object.entries(PROPS).sort((a, b) => a[1].localeCompare(b[1], 'fr')).map(([id, t]) => h('option', { value: id }, t)));
  return h('div', { class: 'group' }, h('h2', {}, 'Faire apparaître'), h('div', { style: 'padding:0 16px 16px;display:flex;gap:8px' }, sel,
    h('button', { class: 'btn', onclick: () => act('prefab.spawn', { id: sel.value }, `${PROPS[sel.value]} : devant toi.`) }, 'Créer')));
}

// Compagnons : état en direct
const VIT = [['HealthStat', 'Santé', '#ff5d52'], ['EnergyStat', 'Énergie', '#a3d672'], ['HydrationStat', 'Soif', '#6fd0e3'], ['FullnessStat', 'Faim', '#f2c25b']];
function friendsPage(p) {
  const boxes = ['kelvin', 'virginia'].map((who, i) => {
    const box = h('div', { class: 'vit' });
    const draw = d => box.replaceChildren(...(typeof d === 'string' ? [h('span', { class: 'vs' }, d)] : [
      h('span', { class: 'vs' }, d.dead ? 'Sans vie' : d.d < 60 ? 'À proximité' : `À ${Math.round(d.d).toLocaleString('fr-CA')} m`),
      ...VIT.map(([k, t, c]) => { const s = d.stats[k]; const f = s && s.max > 0 ? Math.max(0, Math.min(1, s.v / s.max)) : 0; return h('span', { class: 'vb', title: `${t} : ${Math.round(f * 100)} %` }, h('i', { style: `width:${f * 100}%;background:${c}` })); })]));
    draw('Charge une partie');
    const load = () => { if (S.link && S.inWorld) Bridge.act(who + '.stats').then(draw).catch(() => draw('Absent de cette partie')); };
    load(); const iv = setInterval(load, 3000); cleanup.push(() => clearInterval(iv));
    const g = groupEl(p.groups[i]); g.insertBefore(box, g.children[1]);
    return g;
  });
  return [headEl(p), h('div', { class: 'cols' }, boxes)];
}

// Créatures : difficulté officielle
const DIFF = [['enemies', 'Apparition des ennemis', 'b'], ['health', 'Santé des ennemis'], ['damage', 'Dégâts des ennemis'], ['armour', 'Armure des ennemis'], ['aggression', 'Agressivité'], ['parties', 'Groupes de recherche'], ['animals', 'Nombre d’animaux'], ['traps', 'Tes pièges te blessent', 'b'], ['singleUse', 'Contenants à usage unique', 'b'], ['pauseInv', 'Pause dans l’inventaire', 'b']];
function difficultyGroup() {
  const box = h('div');
  const draw = d => box.replaceChildren(...DIFF.map(([k, n, b]) => h('div', { class: 'row set' }, h('div', { class: 'nm' }, h('span', {}, n)), h('div', { class: 'ctl' }, h('div', { class: 'tabs' },
    (b ? [['off', 'Non'], ['on', 'Oui']] : [['low', 'Bas'], ['normal', 'Normal'], ['high', 'Haut']]).map(([v, t]) => h('button', { class: d && d[k] === v ? 'on' : '', onclick: async () => { const r = await act('diff.set', { k, v }, `${n} : ${t.toLowerCase()}.`); if (r) draw(r); } }, t)))))));
  draw(null);
  if (S.link && S.inWorld) Bridge.act('diff.get').then(draw).catch(() => {});
  return h('div', { class: 'group' }, h('h2', {}, 'Difficulté de la partie', h('span', { class: 'tag w', title: 'Reste enregistré dans ta sauvegarde' }, 'mémorisé')), box);
}

// Voyage
let placeTab = 'places', found = null, view = { x: 0, z: 0, k: 1 }, follow = true, placeQ = '';
const COL = { cannibal: '#ff7a3d', creepy: '#ef5b8a', animal: '#a3d672', friend: '#6fd0e3', other: '#9aa69c', place: '#f2c25b', player: '#fff', mark: '#f2c25b', cave: '#b79cf0', bunker: '#f2c25b', poi: '#e9ece4', vehicle: '#6fd0e3' };
async function loadPlaces() { if (S.link && S.inWorld) try { S.places = await Bridge.act('tp.places'); S.places.sort((a, b) => a.name.localeCompare(b.name, 'fr', { numeric: true })); } catch { /* plus tard */ } }
async function loadCars() { if (S.link && S.inWorld) try { S.cars = await Bridge.act('tp.vehicles'); } catch { /* plus tard */ } }
async function loadMap() {
  if (!Bridge.real || S.mapImg) return;
  try {
    S.mapInfo = await (await fetch('https://sotf.cache/map.json')).json();
    const im = new Image();
    im.onload = () => {
      // Version nocturne de la carte, calculée une seule fois.
      const c = document.createElement('canvas'); c.width = im.width; c.height = im.height;
      const g = c.getContext('2d'); g.filter = 'brightness(.5) saturate(.75) contrast(1.15)'; g.drawImage(im, 0, 0);
      S.mapImg = c;
    };
    im.crossOrigin = 'anonymous';
    im.src = 'https://sotf.cache/map.png';
  } catch { /* pas encore extraite */ }
}
function subActors(on) { if (S.link) Bridge.raw({ t: 'sub', actors: on }); }
function travelPage(p) {
  loadMap(); loadPlaces().then(() => drawList());
  subActors(true); cleanup.push(() => subActors(false));
  const cv = h('canvas'), box = h('div', { class: 'map' }, cv);
  const ctx = cv.getContext('2d');
  const W = () => S.mapInfo ? S.mapInfo.w : 4000;
  let pop = null, raf, down = null;
  const px = () => { const r = cv.getBoundingClientRect(), d = devicePixelRatio; if (!r.width) return cv.width; if (cv.width !== Math.round(r.width * d) || cv.height !== Math.round(r.height * d)) { cv.width = Math.round(r.width * d); cv.height = Math.round(r.height * d); } return cv.width; };
  const scale = () => Math.min(cv.width, cv.height) / W() * view.k;
  const toS = q => [cv.width / 2 + (q.x - view.x) * scale(), cv.height / 2 - (q.z - view.z) * scale()];
  const toW = (x, y) => ({ x: view.x + (x - cv.width / 2) / scale(), z: view.z - (y - cv.height / 2) / scale() });
  function draw() {
    raf = requestAnimationFrame(draw);
    px();
    if (follow && S.tick && S.inWorld && view.k > 1.01) { view.x = S.tick.x; view.z = S.tick.z; }
    const s = scale(), w = W(), d = devicePixelRatio;
    ctx.fillStyle = '#0a0f0d'; ctx.fillRect(0, 0, cv.width, cv.height);
    if (S.mapImg) {
      const [x, y] = toS({ x: -w / 2, z: w / 2 });
      ctx.drawImage(S.mapImg, x, y, w * s, (S.mapInfo.h || w) * s);
    } else {
      ctx.strokeStyle = '#18211d'; ctx.lineWidth = 1;
      for (let g = -w / 2; g <= w / 2; g += 250) { let [a, b] = toS({ x: g, z: -w / 2 }), [c, e] = toS({ x: g, z: w / 2 }); ctx.beginPath(); ctx.moveTo(a, b); ctx.lineTo(c, e); ctx.stroke(); [a, b] = toS({ x: -w / 2, z: g }); [c, e] = toS({ x: w / 2, z: g }); ctx.beginPath(); ctx.moveTo(a, b); ctx.lineTo(c, e); ctx.stroke(); }
    }
    const dot = (q, c, r, t) => { const [x, y] = toS(q); if (x < -20 || y < -20 || x > cv.width + 20 || y > cv.height + 20) return; ctx.beginPath(); ctx.arc(x, y, r * d, 0, 7); ctx.fillStyle = c; ctx.fill(); ctx.lineWidth = 1.5 * d; ctx.strokeStyle = '#0a0f0d'; ctx.stroke(); if (t) { ctx.font = `600 ${11 * d}px Bahnschrift`; ctx.lineWidth = 3 * d; ctx.strokeStyle = 'rgba(10,15,13,.9)'; ctx.strokeText(t, x + 8 * d, y + 4 * d); ctx.fillStyle = c; ctx.fillText(t, x + 8 * d, y + 4 * d); } };
    const L = S.ui.layers;
    if (L.place) for (const q of S.places) dot(q, COL[q.kind] || COL.place, 4, view.k > 2.5 ? q.name : '');
    if (L.place) for (const q of S.cars) dot(q, COL.vehicle, 3, view.k > 5 ? q.name : '');
    for (const q of S.ui.marks) dot(q, COL.mark, 5, q.name);
    if (found) for (const q of found.list) dot(q, '#fff', 4);
    for (const a of S.actors) if (L[a.k] && !a.dead) dot(a, COL[a.k], a.k === 'friend' ? 5 : 3, a.k === 'friend' || view.k > 5 ? a.n : '');
    for (const q of S.players) dot(q, COL.player, 5, q.n);
    if (S.tick && S.inWorld) {
      const [x, y] = toS(S.tick);
      ctx.save(); ctx.translate(x, y); ctx.rotate(S.tick.yaw * Math.PI / 180);
      ctx.beginPath(); ctx.moveTo(0, -12 * d); ctx.lineTo(8 * d, 9 * d); ctx.lineTo(0, 4 * d); ctx.lineTo(-8 * d, 9 * d); ctx.closePath();
      ctx.fillStyle = getComputedStyle(document.documentElement).getPropertyValue('--accent'); ctx.fill(); ctx.lineWidth = 2 * d; ctx.strokeStyle = '#0a0f0d'; ctx.stroke(); ctx.restore();
    }
  }
  const closePop = () => { if (pop) { pop.remove(); pop = null; } };
  cv.onwheel = e => {
    e.preventDefault(); closePop();
    const r = cv.getBoundingClientRect(), d = devicePixelRatio, mx = (e.clientX - r.left) * d, my = (e.clientY - r.top) * d, b = toW(mx, my);
    view.k = Math.max(1, Math.min(24, view.k * (e.deltaY < 0 ? 1.2 : 1 / 1.2)));
    if (view.k <= 1.01) { view.x = view.z = 0; } else if (!follow) { const a = toW(mx, my); view.x += b.x - a.x; view.z += b.z - a.z; }
  };
  cv.onpointerdown = e => { down = { x: e.clientX, y: e.clientY, vx: view.x, vz: view.z, moved: false }; cv.setPointerCapture(e.pointerId); };
  cv.onpointermove = e => { if (!down) return; const dx = e.clientX - down.x, dy = e.clientY - down.y; if (Math.hypot(dx, dy) > 4) { down.moved = true; follow = false; closePop(); view.x = down.vx - dx * devicePixelRatio / scale(); view.z = down.vz + dy * devicePixelRatio / scale(); } };
  cv.onpointerup = e => {
    const m = down; down = null;
    if (!m || m.moved) return;
    closePop(); px();
    const r = cv.getBoundingClientRect(), w = toW((e.clientX - r.left) * devicePixelRatio, (e.clientY - r.top) * devicePixelRatio);
    const near = [...S.players, ...S.ui.marks, ...(S.ui.layers.place ? S.places : []), ...S.actors.filter(a => S.ui.layers[a.k])].map(q => ({ q, d: dist(q, w) * scale() / devicePixelRatio })).filter(x => x.d < 11).sort((a, b) => a.d - b.d)[0];
    const q = near ? near.q : w, nm = near ? (q.name || q.n) : `X ${Math.round(w.x)}, Z ${Math.round(w.z)}`;
    pop = h('div', { class: 'pop', style: `left:${Math.min(e.clientX - r.left, r.width - 196)}px;top:${Math.min(e.clientY - r.top, r.height - 130)}px` }, h('b', {}, nm),
      h('button', { class: 'btn pri sm', onclick: () => { closePop(); tp(q, near && nm); } }, 'Me téléporter ici'),
      !near && h('button', { class: 'btn sm', onclick: () => { closePop(); addMark(w); } }, 'Poser un repère'));
    box.append(pop);
  };
  box.append(
    h('div', { class: 'tools' }, h('button', { onclick: () => view.k = Math.min(24, view.k * 1.5), 'aria-label': 'Zoom avant' }, '+'), h('button', { onclick: () => { view.k = Math.max(1, view.k / 1.5); if (view.k <= 1.01) view.x = view.z = 0; }, 'aria-label': 'Zoom arrière' }, '−'), h('button', { title: 'Me suivre', 'aria-label': 'Me suivre', html: I.target, onclick: () => { follow = true; view.k = Math.max(view.k, 4); } })),
    h('div', { class: 'lg' }, [['cannibal', 'Cannibales'], ['creepy', 'Mutants'], ['animal', 'Animaux'], ['friend', 'Compagnons'], ['place', 'Lieux']].map(([k, t]) => h('button', { class: S.ui.layers[k] ? 'on' : '', onclick: e => { S.ui.layers[k] = !S.ui.layers[k]; e.currentTarget.classList.toggle('on'); saveUi(); } }, h('i', { style: `background:${COL[k]}` }), t))));
  draw(); cleanup.push(() => cancelAnimationFrame(raf));

  const bd = h('div', { class: 'bd' }), tabs = h('div', { class: 'tabs' });
  function addMark(at) {
    const n = h('input', { class: 'field', placeholder: 'Nom du repère', style: 'width:100%' });
    const here = at || (S.tick && S.inWorld ? { x: S.tick.x, y: S.tick.y, z: S.tick.z } : null);
    if (!here) return needGame();
    const m = h('div', { class: 'modal' }, h('form', { class: 'box', onsubmit: e => { e.preventDefault(); S.ui.marks.push({ ...here, name: n.value.trim() || 'Repère ' + (S.ui.marks.length + 1) }); saveUi(); m.remove(); placeTab = 'marks'; drawList(); } }, h('h3', {}, at ? 'Repère sur la carte' : 'Repère à ma position'), n, h('div', { class: 'end' }, h('button', { type: 'button', class: 'btn ghost', onclick: () => m.remove() }, 'Annuler'), h('button', { class: 'btn pri' }, 'Enregistrer'))));
    document.body.append(m); n.focus();
  }
  function drawList() {
    tabs.replaceChildren(...[['places', 'Lieux'], ['marks', 'Repères'], ['near', 'Créatures'], ['cars', 'Véhicules'], ...(found ? [['found', found.name]] : [])].map(([k, t]) => h('button', { class: placeTab === k ? 'on' : '', onclick: () => { placeTab = k; drawList(); if (k === 'cars') loadCars().then(drawList); } }, t)));
    const me = S.tick && S.inWorld ? S.tick : null, w = norm(placeQ);
    const row = (q, name, c, del) => h('button', { class: 'pl', onclick: () => tp(q, name) }, h('i', { style: `background:${c}` }), name, h('span', { class: 'd' }, me ? Math.round(dist(q, me)) + ' m' : ''), del ? h('span', { class: 'del', title: 'Supprimer', onclick: e => { e.stopPropagation(); del(); } }, '×') : h('span', { class: 'go' }, 'Aller'));
    let l = [];
    if (placeTab === 'places') l = [...S.players.map(q => row(q, q.n, COL.player)), ...S.places.filter(q => norm(q.name).includes(w)).map(q => row(q, q.name, COL[q.kind] || COL.place))];
    else if (placeTab === 'marks') l = S.ui.marks.filter(q => norm(q.name).includes(w)).map(q => row(q, q.name, COL.mark, () => { S.ui.marks = S.ui.marks.filter(x => x !== q); saveUi(); drawList(); }));
    else if (placeTab === 'cars') l = S.cars.filter(q => norm(q.name).includes(w)).map(q => row(q, q.name, COL.vehicle));
    else if (placeTab === 'found' && found) l = found.list.map((q, i) => row(q, `${found.name} ${i + 1}`, '#fff'));
    else l = S.actors.filter(a => !a.dead && norm(a.n).includes(w)).sort((a, b) => me ? dist(a, me) - dist(b, me) : 0).slice(0, 80).map(a => row(a, a.n, COL[a.k]));
    bd.replaceChildren(...(l.length ? l : [h('div', { class: 'empty', style: 'padding:22px 16px' }, placeTab === 'marks' ? 'Aucun repère. Ajoute ta position actuelle avec le bouton ci-dessus.' : S.inWorld ? 'Rien à afficher.' : 'Charge une partie pour voir la liste.')]));
  }
  drawList();
  const iv = setInterval(() => placeTab === 'near' && drawList(), 2000); cleanup.push(() => clearInterval(iv));
  return [
    headEl(p, h('button', { class: 'btn sm', onclick: () => addMark() }, 'Repère ici'), h('button', { class: 'btn sm', onclick: () => act('tp.back', {}, 'Retour.') }, 'Retour')),
    h('div', { class: 'travel' }, box, h('div', { class: 'list' }, h('div', { class: 'hd' }, tabs, h('input', { class: 'field', placeholder: 'Filtrer', value: placeQ, oninput: e => { placeQ = e.target.value; drawList(); } })), bd)),
    h('div', { style: 'height:16px' }), h('div', { class: 'cols' }, p.groups.map(g => groupEl(g)))
  ];
}

// Console
const hist = []; let histI = 0; const logLines = [];
function consolePage(p) {
  if (S.link && !S.cmds) Bridge.act('console.list').then(l => S.cmds = l).catch(() => {});
  const log = h('div', { class: 'log' }), sg = h('div', { class: 'sg', hidden: true }), inp = h('input', { placeholder: 'Tape une commande', spellcheck: 'false', autocomplete: 'off' });
  let si = 0, cand = [];
  const put = (c, t) => { logLines.push([c, t]); if (logLines.length > 200) logLines.shift(); log.append(h('div', { class: c }, t)); log.scrollTop = 1e9; };
  logLines.forEach(([c, t]) => log.append(h('div', { class: c }, t)));
  if (!logLines.length) log.append(h('div', { class: 'o' }, 'Les commandes de développement du jeu, avec suggestions. Flèches pour naviguer, Tab pour compléter.'));
  const sug = () => {
    const v = inp.value.trim().toLowerCase();
    cand = v && !inp.value.includes(' ') ? (S.cmds || []).filter(c => c.includes(v)).sort((a, b) => b.startsWith(v) - a.startsWith(v) || a.localeCompare(b)).slice(0, 40) : [];
    si = Math.min(si, Math.max(0, cand.length - 1));
    sg.hidden = !cand.length;
    sg.replaceChildren(...cand.map((c, i) => h('button', { type: 'button', class: i === si ? 'on' : '', onclick: () => { inp.value = c + ' '; inp.focus(); sug(); } }, c)));
    if (sg.children[si]) sg.children[si].scrollIntoView({ block: 'nearest' });
  };
  inp.oninput = () => { si = 0; sug(); };
  inp.onkeydown = e => {
    if (e.key === 'Tab' && cand.length) { e.preventDefault(); inp.value = cand[si] + ' '; sug(); }
    else if (e.key === 'ArrowDown' && cand.length) { e.preventDefault(); si = (si + 1) % cand.length; sug(); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); if (cand.length) { si = (si - 1 + cand.length) % cand.length; sug(); } else if (hist.length) { histI = Math.max(0, histI - 1); inp.value = hist[histI] || ''; } }
  };
  const run = async () => {
    const c = inp.value.trim(); if (!c) return;
    inp.value = ''; sug(); hist.push(c); histI = hist.length;
    put('c', c);
    if (!S.link || !S.inWorld) return put('e', 'Charge d’abord une partie.');
    try { await Bridge.act('console', { cmd: c }); put('o', 'Envoyé.'); } catch (e) { put('e', e.message); }
  };
  setTimeout(() => inp.focus(), 30);
  return [headEl(p), h('div', { class: 'term' }, log, h('form', { onsubmit: e => { e.preventDefault(); run(); } }, sg, inp, h('button', { class: 'btn sm pri' }, 'Exécuter')))];
}

// Mods et copies
function libraryPage(p) {
  const mods = h('div'), bk = h('div'), lab = h('input', { class: 'field', placeholder: 'Nom (facultatif)', style: 'flex:1', maxlength: 40 });
  const drawMods = l => mods.replaceChildren(...(l.length ? l.sort((a, b) => b.self - a.self || a.name.localeCompare(b.name)).map(m => h('div', { class: 'mod' + (m.on ? '' : ' off') }, h('div', {}, h('b', { style: 'font-weight:500' }, m.name), h('span', { class: 'v' }, m.version)),
    m.self ? h('span', { class: 'tag', style: 'grid-row:span 2' }, 'ce trainer') : h('button', { class: 'sw' + (m.on ? ' on' : ''), style: 'grid-row:span 2', role: 'switch', 'aria-checked': m.on, 'aria-label': m.name, onclick: async () => { try { drawMods(await Bridge.host('modToggle', { file: m.file, on: !m.on })); toast(`${m.name} ${m.on ? 'désactivé' : 'activé'}. Effectif au prochain lancement.`); } catch (e) { toast(e.message, 'error'); } } }),
    h('small', {}, [m.author && `par ${m.author}`, m.desc].filter(Boolean).join('. ')))) : [h('div', { class: 'empty' }, 'Aucun mod trouvé.')]));
  const drawBk = l => bk.replaceChildren(...(l.length ? l.map(b => h('div', { class: 'mod' }, h('b', { style: 'font-weight:500' }, new Date(b.date).toLocaleString('fr-CA', { dateStyle: 'medium', timeStyle: 'short' })), h('button', { class: 'btn sm', style: 'grid-row:span 2', onclick: async () => { if (!await ask('Restaurer cette copie ?', 'Tes sauvegardes actuelles seront d’abord copiées, puis remplacées.', 'Restaurer')) return; try { const r = await Bridge.host('restore', { name: b.name }); drawBk(r.list); toast('Copie restaurée.'); } catch (e) { toast(e.message, 'error'); } } }, 'Restaurer'), h('small', {}, `${(b.name.replace(/^[\d\-_]+/, '').replace('.zip', '') || 'Copie')}, ${(b.size / 1048576).toFixed(1).replace('.', ',')} Mo`))) : [h('div', { class: 'empty' }, 'Aucune copie pour l’instant.')]));
  Bridge.host('mods').then(drawMods).catch(e => toast(e.message, 'error'));
  Bridge.host('backups').then(drawBk).catch(() => {});
  const mk = async e => { const b = e.currentTarget; b.disabled = true; try { drawBk(await Bridge.host('backup', { label: lab.value })); lab.value = ''; toast('Sauvegardes copiées.'); } catch (x) { toast(x.message, 'error'); } b.disabled = false; };
  return [headEl(p), h('div', { class: 'cols' },
    h('div', { class: 'group' }, h('h2', {}, 'Copies de sauvegardes', h('button', { class: 'btn sm ghost end', onclick: () => Bridge.hostSend('open', { what: 'backups' }) }, 'Ouvrir le dossier')), h('div', { style: 'display:flex;gap:8px;padding:2px 16px 14px' }, lab, h('button', { class: 'btn pri', onclick: mk }, 'Copier maintenant')), bk),
    h('div', { class: 'group' }, h('h2', {}, 'Mods RedLoader', h('button', { class: 'btn sm ghost end', onclick: () => Bridge.hostSend('open', { what: 'mods' }) }, 'Ouvrir le dossier')), S.status.running ? h('div', { class: 'empty' }, 'Ferme le jeu pour activer ou désactiver un mod.') : null, mods))];
}

// Réglages
function settingsPage(p) {
  const sw = (on, fn) => { const b = h('button', { class: 'sw' + (on ? ' on' : ''), role: 'switch', 'aria-checked': on, onclick: () => { on = !on; b.classList.toggle('on', on); b.setAttribute('aria-checked', on); fn(on); } }); return b; };
  const row = (n, d, c) => h('div', { class: 'row' }, h('div', {}, h('div', { class: 'nm' }, h('span', {}, n)), d && h('div', { class: 'ds' }, d)), h('div', { class: 'ctl' }, c));
  const kb = h('button', { class: 'btn sm', onclick: () => capture(kb, async s => { if (!s) return; try { S.hotkey = await Bridge.host('hotkey', { key: s }); toast('Nouvelle touche : ' + S.hotkey); render(true); } catch (e) { toast(e.message, 'error'); } }) }, S.hotkey);
  const st = S.status, keys = Object.entries(S.hotkeys).filter(([id]) => ROWS[id]);
  const pushOpt = () => { pushOptions(); saveUi(); };
  return [headEl(p), h('div', { class: 'cols' },
    h('div', { class: 'group' }, h('h2', {}, 'Utilisation'),
      row('Ouvrir et fermer le trainer', 'Fonctionne pendant que tu joues.', kb),
      row('Rester au-dessus du jeu', 'Visible même quand tu cliques dans le jeu.', sw(S.opt.topmost, on => { S.opt.topmost = on; Bridge.hostSend('topmost', { on }); saveUi(); })),
      row('Pause automatique', 'En solo, le jeu attend quand le trainer est devant.', sw(S.opt.pause, on => { S.opt.pause = on; pushOpt(); if (S.link) Bridge.raw({ t: 'overlay', open: true }); })),
      row('Messages dans le jeu', 'Quand un raccourci change une option.', sw(S.opt.hudToasts, on => { S.opt.hudToasts = on; pushOpt(); })),
      row('Reprendre mes options', 'Réactive les mêmes au prochain lancement.', sw(S.opt.restore, on => { S.opt.restore = on; pushOpt(); })),
      row('Couleur', '', h('div', { class: 'swatches' }, [['ember', '#ff7a3d', 'Braise'], ['moss', '#a3d672', 'Mousse'], ['ice', '#6fd0e3', 'Glace'], ['gold', '#f2c25b', 'Or']].map(([id, c, t]) => h('button', { class: S.ui.accent === id ? 'on' : '', style: `background-color:${c}`, title: t, 'aria-label': t, onclick: () => { S.ui.accent = id; accent(); saveUi(); render(true); } }))))),
    h('div', { class: 'group' }, h('h2', {}, 'Raccourcis', keys.length ? h('button', { class: 'btn sm ghost end', onclick: async () => { if (await ask('Effacer tous les raccourcis ?', '', 'Effacer')) { S.hotkeys = {}; pushHotkeys(); saveUi(); render(true); } } }, 'Tout effacer') : null),
      keys.length ? keys.map(([id, k]) => row(label(ROWS[id]), '', h('button', { class: 'btn sm', onclick: e => recordKey(ROWS[id], e.currentTarget) }, k))) : h('div', { class: 'empty' }, 'Passe la souris sur une option et clique sur le clavier pour lui donner une touche. Retour arrière l’efface.')),
    h('div', { class: 'group' }, h('h2', {}, 'Installation'),
      row('Jeu', st.game || 'Introuvable', h('button', { class: 'btn sm', onclick: pickGame }, 'Changer')),
      row('RedLoader', st.redloader ? `Version ${st.redVersion || 'inconnue'}` : 'Nécessaire au trainer', st.redloader && !st.redOld ? h('span', { class: 'tag' }, 'présent') : h('button', { class: 'btn sm pri', disabled: st.running, onclick: e => installRed(e.currentTarget) }, st.redOld ? 'Mettre à jour' : 'Installer')),
      row('Mod du trainer', { ok: 'À jour', outdated: 'Une version plus récente est prête', missing: 'Pas installé' }[st.mod] || '', h('span', { style: 'display:flex;gap:8px' }, st.mod !== 'missing' && h('button', { class: 'btn sm ghost danger', onclick: async () => { if (await ask('Retirer le mod du jeu ?', 'Tes réglages et tes copies sont conservés.', 'Retirer')) try { S.status = await Bridge.host('uninstall'); render(true); toast('Mod retiré.'); } catch (e) { toast(e.message, 'error'); } } }, 'Retirer'), h('button', { class: 'btn sm' + (st.mod === 'ok' ? '' : ' pri'), onclick: install }, st.mod === 'ok' ? 'Réinstaller' : st.mod === 'outdated' ? 'Mettre à jour' : 'Installer'))),
      row('Dossier des sauvegardes', '', h('button', { class: 'btn sm', onclick: () => Bridge.hostSend('open', { what: 'saves' }) }, 'Ouvrir')),
      row('Version du trainer', st.version || '', h('button', { class: 'btn sm', onclick: () => Bridge.hostSend('open', { what: 'site' }) }, 'Voir les nouveautés')),
      row('Rapport de dépannage', 'Copie l’état du jeu dans le presse-papiers.', h('button', { class: 'btn sm', onclick: report }, 'Copier'))))];
}

async function report() {
  const r = { statut: S.status, lien: S.link, partie: S.inWorld, actives: Object.keys(S.vals).filter(isActive) };
  if (S.link) try { r.jeu = await Bridge.act('diag'); } catch (e) { r.jeu = e.message; }
  try { await Bridge.host('copy', { text: JSON.stringify(r, null, 1) }); toast('Rapport copié.'); } catch (e) { toast(e.message, 'error'); }
}

// ── Fond topographique (lignes de niveau) ─────────────────────
function contour() {
  const c = $('#contour'), r = c.getBoundingClientRect(), d = devicePixelRatio;
  if (!r.width) return;
  c.width = r.width * d; c.height = r.height * d;
  const g = c.getContext('2d'), st = 7 * d, f = (x, y) => { const u = x / d / 90, v = y / d / 90; return Math.sin(u * 1.3 + Math.sin(v * .9) * 1.4) + Math.cos(v * 1.1 + Math.sin(u * .7 + 2) * 1.6) + .5 * Math.sin((u + v) * 1.9); };
  g.lineWidth = d;
  for (let l = -2.4, n = 0; l < 2.5; l += .28, n++) {
    g.strokeStyle = n % 4 ? '#17201c' : '#202c26'; g.beginPath();
    for (let y = 0; y < c.height; y += st) for (let x = 0; x < c.width; x += st) {
      const a = f(x, y) - l, b = f(x + st, y) - l, e = f(x + st, y + st) - l, h2 = f(x, y + st) - l, p = [];
      if (a * b < 0) p.push(x + st * a / (a - b), y); if (b * e < 0) p.push(x + st, y + st * b / (b - e));
      if (e * h2 < 0) p.push(x + st * h2 / (h2 - e), y + st); if (h2 * a < 0) p.push(x, y + st * a / (a - h2));
      if (p.length >= 4) { g.moveTo(p[0], p[1]); g.lineTo(p[2], p[3]); }
    }
    g.stroke();
  }
}

// ── Réception ─────────────────────────────────────────────────
const tickFns = new Set();
const accent = () => document.documentElement.dataset.accent = S.ui.accent;
Bridge.on((from, m) => {
  if (from === 'host') {
    if (m.t === 'init') {
      S.status = m.status; S.hotkey = m.hotkey;
      const u = m.settings && m.settings.ui;
      if (u) { const { hotkeys, opt, ...ui } = u; S.ui = { ...S.ui, ...ui, layers: { ...S.ui.layers, ...(ui.layers || {}) } }; S.hotkeys = hotkeys || {}; S.opt = { ...S.opt, ...(opt || {}) }; }
      accent(); drawNav(); drawLink(); drawDial(); render(); drawActive(); contour();
    } else if (m.t === 'status') { S.status = m.s; drawLink(); if (['home', 'settings', 'library'].includes(S.page) && !S.q) { render(true); drawActive(); } }
    else if (m.t === 'active') { S.active = m.on; if (S.link) Bridge.raw({ t: 'overlay', open: m.on }); }
    else if (m.t === 'progress') { if (S.redBtn) S.redBtn.textContent = `${m.p} %`; }
    else if (m.t === 'denied') toast('Le jeu est lancé en administrateur. Lance aussi le trainer en administrateur, ou relance le jeu normalement.', 'error');
    else if (m.t === 'hotkeyFail') toast(`La touche ${m.key} est prise par une autre application. Change-la dans Réglages.`, 'error');
    else if (m.t === 'link') {
      S.link = m.on;
      if (!m.on) { S.inWorld = false; S.tick = null; S.actors = []; S.players = []; S.vals = {}; S.features = S.actions = null; }
      drawLink(); drawDial(); render(true); drawActive(); drawNavCounts();
    }
    return;
  }
  switch (m.t) {
    case 'hello':
      S.link = true; S.inWorld = m.inWorld; S.vals = m.state || {};
      S.features = new Set(m.features); S.actions = new Set(m.actions);
      Bridge.raw({ t: 'labels', map: Object.fromEntries(Object.values(ROWS).map(r => [r.id, label(r)])) });
      pushHotkeys(); pushOptions();
      if (S.active) Bridge.raw({ t: 'overlay', open: true });
      drawLink(); drawDial(); render(true); drawActive(); drawNavCounts(); loadItems();
      break;
    case 'world': S.inWorld = m.inWorld; if (!m.inWorld) { S.tick = null; S.actors = []; spawnList = null; S.places = []; S.cars = []; } drawLink(); drawDial(); render(true); drawActive(); if (m.inWorld) loadItems(); break;
    case 'state': S.vals[m.id] = m.value; refresh(m.id); break;
    case 'stateAll': S.vals = m.state; render(true); drawActive(); drawNavCounts(); break;
    case 'tick': S.tick = m; S.inWorld = true; drawDial(); tickFns.forEach(f => f()); break;
    case 'actors': {
      const ch = S.mp !== m.mp || S.host !== m.host;
      if (m.list) S.actors = m.list;
      S.players = m.players; S.mp = m.mp; S.host = m.host;
      if (ch) { drawLink(); render(true); drawActive(); }
      break;
    }
    case 'icons': S.iconRev++; drawGrid(); break;
    case 'map': S.mapImg = null; loadMap(); break;
    case 'toast': toast(m.msg, m.kind === 'error' ? 'error' : 'info'); break;
  }
});

// ── Clavier et fenêtre ────────────────────────────────────────
$('#q').oninput = e => { S.q = e.target.value.trim(); drawNav(); render(); if (!S.q) drawActive(); };
document.addEventListener('keydown', e => {
  if (e.ctrlKey && e.key.toLowerCase() === 'k') { e.preventDefault(); $('#q').focus(); $('#q').select(); }
  else if (e.key === 'Escape') {
    if (document.activeElement && document.activeElement !== document.body && document.activeElement.matches('input')) { if (document.activeElement.id === 'q' && S.q) { $('#q').value = ''; S.q = ''; drawNav(); render(); drawActive(); } document.activeElement.blur(); }
    else Bridge.hostSend('hide');
  }
});
$('#w-min').onclick = () => Bridge.hostSend('min');
$('#w-max').onclick = () => Bridge.hostSend('max');
$('#w-close').onclick = () => Bridge.hostSend('close');
addEventListener('resize', () => { clearTimeout(contour.t); contour.t = setTimeout(contour, 120); });

try { S.items = JSON.parse(localStorage.items || 'null'); } catch { /* ignore */ }
if (CATALOG.some(p => '#' + p.id === location.hash)) S.page = location.hash.slice(1);
drawNav(); drawDial(); drawLink();
Bridge.hostSend('ready');
