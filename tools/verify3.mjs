// Dernière vérification en jeu : coût des options, éclairage, caméra libre, ramassage, compagnons.
// Usage : node tools/verify3.mjs <dossier des captures>   (mod compilé avec -Dev)
import net from 'node:net';
import { execFileSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const out = process.argv[2];
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1'); s.setEncoding('utf8');
let buf = '', hello, tick, actors, rid = 1; const waits = new Map(), toasts = [];
s.on('error', e => { console.log('ERR', e.message); process.exit(1); });
s.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (!l) continue; const m = JSON.parse(l); if (m.t === 'hello') hello = m; if (m.t === 'tick') tick = m; if (m.t === 'actors') actors = m; if (m.t === 'toast') toasts.push(m.msg); if (m.t === 'res') { waits.get(m.rid)?.(m); waits.delete(m.rid); } } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
while (!hello) await sleep(100);
const raw = m => s.write(JSON.stringify(m) + '\n');
const set = (id, value) => raw({ t: 'set', id, value });
const act = (id, args = {}) => new Promise(r => { const n = rid++; waits.set(n, r); raw({ t: 'act', id, args, rid: n }); setTimeout(() => r({ ok: false, err: 'timeout' }), 20000); });
const diag = async () => (await act('diag')).data || {};
const J = x => JSON.stringify(x);
const shot = async n => { await act('diag.shot', { path: `${out}/${n}.png` }); await sleep(1000); };
const key = (vk, hold = 80, ...x) => execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(here, 'keys.ps1'), '-Vk', String(vk), '-Hold', String(hold), ...x]).toString().trim();

console.log('options', hello.features.length, 'actions', hello.actions.length);
for (const id of ['god', 'warm', 'hunger', 'thirst', 'ghost']) set(id, true);
let d = await diag(); console.log('kelvin', d.kelvin, '|', d.build, '| volumes', d.volumes);
console.log('perf', J((await act('diag.perf')).data)); console.log('perf 2', J((await act('diag.perf')).data));

await act('time.set', { h: 11 }); await act('tp', { x: -450, z: 700 }); await sleep(9000);
console.log('perf zone', J((await act('diag.perf')).data));
const all = ['stamina', 'rest', 'breath', 'healthy', 'nofire', 'noblood', 'armor', 'nofall', 'ammo', 'rapid', 'batteries', 'magnet', 'infLogs', 'fires', 'fastCook', 'fastDry', 'water', 'fastGrow', 'noRain', 'noFog', 'aura', 'oneHitKill', 'kelvin.god', 'kelvin.needs', 'esp.enemy', 'esp.animal', 'esp.friend', 'esp.item', 'lamp', 'coords', 'crosshair'];
for (const id of all) set(id, true); for (const [id, v] of [['speed', 1.5], ['jump', 1.5], ['swim', 1.5], ['gravity', 0.9], ['craftSpeed', 5], ['zip.speed', 2]]) set(id, v);
await sleep(2500); console.log('coût par option (ms)', J((await act('diag.tick')).data)); console.log('coût par option (ms)', J((await act('diag.tick')).data.slice(0, 8)));
await shot('30_tout'); raw({ t: 'resetAll' }); await sleep(800); for (const id of ['god', 'warm', 'hunger', 'thirst', 'ghost']) set(id, true);

console.log('--- ramassage');
set('stack', 20); await sleep(500); let n0 = (await diag()).sticks; await act('items.spawn', { id: 392, n: 4 }); await sleep(2500);
console.log('ramasser', J((await act('items.collect', { radius: 12 })).data)); await sleep(1200); let n1 = (await diag()).sticks; console.log('bâtons', n0, '->', n1);
await act('items.spawn', { id: 392, n: 3 }); await sleep(1500); set('magnetRadius', 10); set('magnet', true); await sleep(3000); set('magnet', false); console.log('aimant', n1, '->', (await diag()).sticks); set('stack', 1);

console.log('--- compagnon');
console.log('appel', J(await act('kelvin.here')).slice(0, 80)); await sleep(4000); raw({ t: 'sub', actors: true }); await sleep(2500);
const k = actors?.list?.find(a => a.n === 'Kelvin'); console.log('Kelvin à', k ? Math.hypot(k.x - tick.x, k.z - tick.z).toFixed(1) + ' m' : 'introuvable', 'actif', k?.on, '| créatures envoyées', actors?.list?.length); raw({ t: 'sub', actors: false });
console.log('véhicules', (await act('tp.vehicles')).data?.length, 'lieux', (await act('tp.places')).data?.length);

console.log('--- batteries');
await act('items.equip', { id: 471 }); await sleep(3500); const b0 = (await diag()).flash; await sleep(8000); const b1 = (await diag()).flash; set('batteries', true); await sleep(600); const b2 = (await diag()).flash; await sleep(8000); const b3 = (await diag()).flash; set('batteries', false);
console.log('sans :', b0, '->', b1, '| avec :', b2, '->', b3);

console.log('--- lumière');
await act('time.set', { h: 1 }); await sleep(3000); await shot('31_nuit'); set('lamp', true); for (const [n, v] of [['a', 0.3], ['b', 1], ['c', 4]]) { set('lampPower', v); await sleep(1800); await shot('32_vision_' + n); } set('lampPower', 1); set('lamp', false);
await act('time.set', { h: 11 }); await sleep(2500); await shot('33_brouillard'); set('noFog', true); await sleep(2500); await shot('34_sans'); set('noFog', false); await sleep(1500); await shot('35_retour');

console.log('--- caméra libre');
key(0, 0, '-Focus'); d = await diag(); const p0 = d.pos, c0 = d.cam; set('freecam', true); await sleep(1200); key(0x57, 1000); await sleep(400); d = await diag(); console.log('caméra', c0, '->', d.cam, '| joueur', p0 === d.pos ? 'immobile' : 'a bougé'); set('freecam', false); await sleep(1200); d = await diag(); console.log('retour', d.cam);

d = await diag(); console.log('kelvin', d.kelvin, 'erreurs', J(d.erreurs), 'toasts', J(toasts));
raw({ t: 'resetAll' }); await sleep(800); set('god', true); set('warm', true); set('ghost', true); await sleep(300); s.end(); process.exit(0);
