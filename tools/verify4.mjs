// Vérifie batteries, vision claire, brouillard, grottes, campement et Virginia. Mod compilé avec -Dev.
// Usage : node tools/verify4.mjs <dossier des captures>
import net from 'node:net';
const out = process.argv[2];
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1'); s.setEncoding('utf8');
let buf = '', hello, tick, rid = 1; const waits = new Map(), toasts = [];
s.on('error', e => { console.log('ERR', e.message); process.exit(1); });
s.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (!l) continue; const m = JSON.parse(l); if (m.t === 'hello') hello = m; if (m.t === 'tick') tick = m; if (m.t === 'toast') toasts.push(m.msg); if (m.t === 'res') { waits.get(m.rid)?.(m); waits.delete(m.rid); } } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
while (!hello) await sleep(100);
const raw = m => s.write(JSON.stringify(m) + '\n');
const set = (id, value) => raw({ t: 'set', id, value });
const act = (id, args = {}) => new Promise(r => { const n = rid++; waits.set(n, r); raw({ t: 'act', id, args, rid: n }); setTimeout(() => r({ ok: false, err: 'timeout' }), 20000); });
const val = async (id, args) => { const r = await act(id, args); return r.ok ? r.data : '!' + r.err; };
const diag = async () => (await act('diag')).data || {};
const J = x => JSON.stringify(x);
const shot = async n => { await act('diag.shot', { path: `${out}/${n}.png` }); await sleep(1000); };
console.log('options', hello.features.length, 'actions', hello.actions.length);
for (const id of ['god', 'warm', 'hunger', 'thirst', 'ghost']) set(id, true);
await sleep(500);
let d = await diag(); console.log('kelvin', d.kelvin, '|', d.build, '| brouillard', d.volumes);

console.log('--- interceptions');
console.log('structures, sans :', await val('dev.struct')); set('solidBuild', true); await sleep(200); console.log('structures, avec :', await val('dev.struct')); set('solidBuild', false);
console.log('fabrication, sans :', await val('dev.craft')); set('freeCraft', true); await sleep(200); console.log('fabrication, avec :', await val('dev.craft')); set('freeCraft', false);

console.log('--- batteries');
await act('items.equip', { id: 471 }); await sleep(3500); const b0 = (await diag()).flash; await sleep(6000); const b1 = (await diag()).flash; set('batteries', true); await sleep(900); const b2 = (await diag()).flash; await sleep(6000); const b3 = (await diag()).flash; set('batteries', false);
console.log('sans :', b0, '->', b1, '| avec :', b2, '->', b3);
console.log('consommable', J(await val('items.remove', { id: 441, n: 3 })), J(await val('diag.consume', { id: 441 })), 'puis avec option :', (set('infFood', true), await sleep(300), J(await val('diag.consume', { id: 441 })))); set('infFood', false);

console.log('--- campement');
await act('time.set', { h: 11 }); await act('tp', { x: -520, z: 745 }); await sleep(9000); console.log('position', tick.x.toFixed(0), tick.y.toFixed(0), tick.z.toFixed(0));
const rec = await val('dev.recipes'); const find = re => (Array.isArray(rec) ? rec : []).filter(x => re.test(x));
console.log('recettes', Array.isArray(rec) ? rec.length : rec, '|', find(/rain|catch|water|planter|garden|plot|dry|fire|cook/i).join(' , '));
const id = re => { const x = find(re)[0]; return x ? +x.split(':')[0] : null; };
for (const [n, re, side] of [['eau', /rain|catcher/i, -6], ['potager', /planter|garden|plot/i, -2], ['séchoir', /dry/i, 2], ['feu', /fire/i, 6]]) { const k = id(re); console.log('pose', n, k == null ? 'introuvable' : J(await val('dev.place', { id: k, d: 5, side }))); await sleep(900); }
await sleep(3000); console.log('plantés', J(await val('dev.plant')), 'viandes', J(await val('dev.meat')), 'feux', J(await val('dev.fire', { fuel: 3 }))); await sleep(2000);
console.log('avant ', J(await val('dev.camp')));
for (const x of ['water', 'fastGrow', 'fastDry', 'fires']) set(x, true); await sleep(7000);
console.log('après ', J(await val('dev.camp'))); await shot('40_camp');
for (const x of ['water', 'fastGrow', 'fastDry', 'fires']) set(x, false);

console.log('--- Virginia');
console.log('création', J(await act('virginia.spawn')).slice(0, 90)); await sleep(5000);
let v = await val('virginia.stats'); console.log('état', typeof v === 'string' ? v : `sans vie ${v.dead} à ${v.d.toFixed(0)} m santé ${J(v.stats.HealthStat)} stats ${Object.keys(v.stats).length}`);
for (const a of ['virginia.heal', 'virginia.love', 'virginia.here', 'virginia.revive']) console.log(a, J(await act(a)).slice(0, 110)); set('virginia.god', true); set('virginia.needs', true); await sleep(2500); set('virginia.god', false); set('virginia.needs', false);

console.log('--- lumière');
await act('time.set', { h: 1 }); await sleep(3500); await shot('41_nuit'); set('lamp', true);
for (const [n, p] of [['a', 0.3], ['b', 1], ['c', 3]]) { set('lampPower', p); await sleep(1800); await shot('42_claire_' + n); } console.log('lampe', (await diag()).lamp); set('lampPower', 1); set('lamp', false);
await act('time.set', { h: 8 }); await sleep(3500); await shot('43_brouillard'); console.log('brouillard', (await diag()).volumes); set('noFog', true); await sleep(2500); console.log('sans', (await diag()).volumes); await shot('44_sans'); set('noFog', false); await sleep(1500); console.log('retour', (await diag()).volumes);

console.log('--- grottes et bunkers');
const places = await val('tp.places');
for (const n of ['Grotte A, entrée 1', 'Grotte C, entrée 2', 'Grotte F, entrée 1', 'Bunker A', 'Bunker E (nourriture), entrée 1', 'Bunker G (luxe)']) {
  const q = places.find(x => x.name === n); if (!q) { console.log('absent', n); continue; }
  await act('tp', { x: q.x, y: q.y, z: q.z }); await sleep(6500);
  console.log(n.padEnd(34), 'visé y', q.y.toFixed(0), '-> y', tick.y.toFixed(0), 'écart', Math.hypot(tick.x - q.x, tick.z - q.z).toFixed(0) + ' m', 'grotte', tick.cave);
  if (n.startsWith('Grotte A')) { await shot('45_grotte'); set('lamp', true); await sleep(1800); await shot('46_grotte_claire'); set('lamp', false); }
}
await act('tp', { x: -520, z: 745 }); await sleep(6000);
console.log('--- tyrolienne', J(await val('dev.zip'))); await sleep(1500); console.log('avant', (await val('dev.camp')).tyroliennes); set('zip.speed', 3); await sleep(3800); console.log('x3', (await val('dev.camp')).tyroliennes); set('zip.speed', 1); await sleep(800); console.log('remis', (await val('dev.camp')).tyroliennes);
d = await diag(); console.log('kelvin', d.kelvin, 'erreurs', J(d.erreurs), 'toasts', J(toasts));
raw({ t: 'resetAll' }); await sleep(800); for (const x of ['god', 'warm', 'ghost']) set(x, true); await sleep(300); s.end(); process.exit(0);
