// Vérifie en jeu les options ajoutées après coup. Nécessite un mod compilé avec -Dev.
// Usage : node tools/verify2.mjs <dossier des captures>
import net from 'node:net';
import { execFileSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const out = process.argv[2];
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1'); s.setEncoding('utf8');
let buf = '', hello, tick, rid = 1; const waits = new Map(), states = {}, toasts = [];
s.on('error', e => { console.log('ERR', e.message); process.exit(1); });
s.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (!l) continue; const m = JSON.parse(l); if (m.t === 'hello') hello = m; if (m.t === 'tick') tick = m; if (m.t === 'state') states[m.id] = m.value; if (m.t === 'toast') toasts.push(m.msg); if (m.t === 'res') { waits.get(m.rid)?.(m); waits.delete(m.rid); } } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
while (!hello) await sleep(100);
const raw = m => s.write(JSON.stringify(m) + '\n');
const set = (id, value) => raw({ t: 'set', id, value });
const act = (id, args = {}) => new Promise(r => { const n = rid++; waits.set(n, r); raw({ t: 'act', id, args, rid: n }); setTimeout(() => r({ ok: false, err: 'timeout' }), 15000); });
const diag = async () => (await act('diag')).data || {};
const J = x => JSON.stringify(x);
const shot = async n => { await act('diag.shot', { path: `${out}/${n}.png` }); await sleep(1000); };
const key = (vk, hold = 80, ...x) => execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(here, 'keys.ps1'), '-Vk', String(vk), '-Hold', String(hold), ...x]).toString().trim();
async function toggle(id, keys, on = true, ms = 700) {
  keys = [].concat(keys);
  const a = await diag(); set(id, on); await sleep(ms); const b = await diag();
  set(id, typeof on === 'boolean' ? !on : hello.state[id]); await sleep(ms); const c = await diag();
  const p = d => keys.map(k => J(d[k])).join(',');
  console.log(`${p(a) !== p(b) ? (p(a) === p(c) ? 'OK   ' : 'RESTE') : 'AUCUN'} ${id.padEnd(14)} ${p(a)} -> ${p(b)} -> ${p(c)}`);
}
const missing = ['solidBuild', 'noKnockdown', 'freeCraft', 'keepItems'].filter(x => !hello.features.includes(x));
console.log('options', hello.features.length, 'actions', hello.actions.length, 'interceptions manquantes', J(missing));
set('god', true); set('warm', true); set('hunger', true); set('thirst', true);
let d = await diag(); console.log('kelvin', d.kelvin, 'monde', d.world, d.build, 'fogs', d.fogs, d.fullscreen);
console.log('perf', J((await act('diag.perf')).data));

const part = process.argv[3] || 'all';
if (part === 'all' || part === '1') {
console.log('--- valeurs');
await toggle('bulletSpeed', 'bulletSpeed', 2); await toggle('tight', 'cone'); await toggle('craftSpeed', 'craft', 8, 900); await toggle('skipAnims', 'skipAnims');
await toggle('sled.speed', 'sled', 3); await toggle('zip.speed', 'zips', 3, 3500); await toggle('noFinalDeath', 'blockDeath'); await toggle('respawnHere', 'respawnHere');
await toggle('noFog', 'fogs', true, 2500); await toggle('oneHitTree', 'oneHitTree'); await toggle('lockTime', 'timeSpeed'); await toggle('stack', 'rope', 10);

console.log('--- pause automatique');
raw({ t: 'options', map: { restore: false, hudToasts: true, pause: true } }); raw({ t: 'overlay', open: true }); await sleep(500); console.log('ouvert', (await diag()).timeScale);
raw({ t: 'overlay', open: false }); await sleep(500); console.log('fermé', (await diag()).timeScale); raw({ t: 'options', map: { restore: false, hudToasts: true, pause: false } });

console.log('--- ramassage');
set('stack', 20); await sleep(500); d = await diag(); const n0 = d.sticks;
await act('items.spawn', { id: 392, n: 4 }); await sleep(2500); console.log('collect', J((await act('items.collect', { radius: 12 })).data)); await sleep(1500); console.log('bâtons', n0, '->', (await diag()).sticks);
await act('items.spawn', { id: 392, n: 3 }); await sleep(1500); const n1 = (await diag()).sticks; set('magnetRadius', 10); set('magnet', true); await sleep(3000); set('magnet', false); console.log('aimant', n1, '->', (await diag()).sticks); set('magnetRadius', 4); set('stack', 1);

console.log('--- batteries');
await act('items.equip', { id: 471 }); await sleep(3500); d = await diag(); console.log('lampe', d.flash, 'main droite', d.heldItem);

console.log('--- renversement');
set('god', true); await act('diag.knock'); await sleep(900); console.log('sans protection', J((await act('diag.mid')).data)); await sleep(6000);
set('noKnockdown', true); await sleep(300); await act('diag.knock'); await sleep(900); console.log('inébranlable', J((await act('diag.mid')).data)); set('noKnockdown', false); await sleep(2500);

console.log('--- déplacement vers une zone boisée');
await act('time.set', { h: 11 }); await act('tp', { x: -450, z: 700 }); await sleep(8000); set('ghost', true);
console.log('kelvin.here', J(await act('kelvin.here')).slice(0, 90));
let r = await act('trees.cut', { radius: 25 }); await sleep(2000); console.log('coupés', J(r.data)); await act('trees.regrow'); await sleep(3000); console.log('après repousse, coupés', J((await act('trees.cut', { radius: 25 })).data));
}
if (part === 'all' || part === '2') {
if (part === '2') { await act('time.set', { h: 11 }); await act('tp', { x: -450, z: 700 }); await sleep(5000); set('ghost', true); }
console.log('brisés', J((await act('objects.break', { radius: 15 })).data));
for (const id of ['GolfCart', 'SnowCart', 'LogSled', 'WoodenCrate']) { const q = await act('prefab.spawn', { id, dist: 6 }); console.log('apparition', id, q.ok || q.err); await sleep(700); }
await sleep(1500); await shot('10_prefabs');
for (const a of ['items.refill', 'repair', 'time.morning', 'clean', 'sleepReset', 'event.clear']) { const q = await act(a, a === 'repair' ? { radius: 60 } : {}); console.log(a, q.ok ? 'OK ' + J(q.data ?? '') : q.err); await sleep(400); }
await act('time.set', { h: 11 });
for (const id of ['fires', 'fastCook', 'fastDry', 'water', 'fastGrow', 'solidBuild', 'freeCraft', 'keepItems', 'infFood', 'batteries', 'noRain', 'noBlood']) { if (!hello.features.includes(id)) continue; set(id, true); await sleep(1300); set(id, false); }
console.log('difficulté', J((await act('diff.get')).data));

console.log('--- visuel');
await act('ai.spawn', { id: 14, n: 2, dist: 12 }); await act('ai.spawn', { id: 33, n: 2, dist: 16 }); await sleep(2500); set('aiFreeze', true);
for (const e of ['esp.enemy', 'esp.animal', 'esp.friend', 'esp.item', 'coords', 'crosshair']) set(e, true); await sleep(2500); await shot('11_esp');
for (const e of ['esp.enemy', 'esp.animal', 'esp.friend', 'esp.item', 'coords', 'crosshair']) set(e, false);
await act('time.set', { h: 1 }); await sleep(3000); await shot('12_nuit'); set('lamp', true); await sleep(2000); await shot('13_lampe'); set('lamp', false);
await act('time.set', { h: 11 }); await sleep(2500); await shot('14_brouillard'); set('noFog', true); await sleep(2500); await shot('15_sansbrouillard'); set('noFog', false);
set('noHud', true); await sleep(4500); await shot('16_sanshud'); set('noHud', false);

console.log('--- clavier');
console.log(key(0, 0, '-Focus'));
set('fly', true); await sleep(600); let p0 = { ...tick }; console.log(key(0x57, 1200)); await sleep(500); console.log('vol avant', Math.hypot(tick.x - p0.x, tick.y - p0.y, tick.z - p0.z).toFixed(1), 'm'); p0 = { ...tick }; key(0x20, 1000); await sleep(400); console.log('vol haut', (tick.y - p0.y).toFixed(1), 'm'); set('fly', false); await sleep(400); d = await diag(); console.log('après vol : cinématique', d.kinematic, 'contrôleur', d.fpcEnabled, 'chute', d.fallDmg); await sleep(4000);
set('speed', 4); await sleep(500); p0 = { ...tick }; key(0x57, 1000); await sleep(300); console.log('marche x4', Math.hypot(tick.x - p0.x, tick.z - p0.z).toFixed(1), 'm'); set('speed', 1);
d = await diag(); const c0 = d.cam; set('freecam', true); await sleep(1000); key(0x57, 900); await sleep(400); d = await diag(); console.log('caméra libre', c0, '->', d.cam, d.camName, 'joueur', d.pos); await shot('17_freecam'); set('freecam', false); await sleep(1500); d = await diag(); console.log('retour caméra', d.cam, d.camName);
raw({ t: 'labels', map: { ghost: 'Fantôme', heal: 'Tout remettre à neuf' } }); raw({ t: 'hotkeys', map: { ghost: 'Keypad9', heal: 'Ctrl+Keypad8' } }); await sleep(400); delete states.ghost;
key(0x69, 80); await sleep(400); console.log('raccourci Keypad9 -> ghost', states.ghost); await shot('18_toast'); key(0x69, 80); await sleep(300); console.log('encore', states.ghost);
raw({ t: 'hotkeys', map: {} });

}
console.log('--- bilan');
d = await diag(); console.log('kelvin', d.kelvin, 'monde', d.world, 'erreurs', J(d.erreurs), 'toasts', J(toasts));
raw({ t: 'resetAll' }); await sleep(800); d = await diag();
console.log('après remise à zéro', J({ god: d.god, walk: d.walk, run: d.run, jump: d.jump, gravity: d.gravity, fall: d.fallDmg, ts: d.timeScale, axe: d.axeDmg, bullet: d.bulletDmg, rope: d.rope, kv: d.kv, fog: d.fogs, ghost: d.ghost, ai: d.aiPaused }));
set('god', true); set('warm', true);
await sleep(300); s.end(); process.exit(0);
