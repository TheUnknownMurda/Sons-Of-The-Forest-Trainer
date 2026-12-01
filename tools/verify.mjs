// Vérifie l'effet réel des options en comparant les valeurs du jeu avant / pendant / après.
import net from 'node:net';
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1'); s.setEncoding('utf8');
let buf = '', hello, tick, rid = 1; const waits = new Map();
s.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (!l) continue; const m = JSON.parse(l); if (m.t === 'hello') hello = m; if (m.t === 'tick') tick = m; if (m.t === 'res') { waits.get(m.rid)?.(m); waits.delete(m.rid); } } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
while (!hello) await sleep(100);
const set = (id, value) => s.write(JSON.stringify({ t: 'set', id, value }) + '\n');
const act = (id, args = {}) => new Promise(r => { const n = rid++; waits.set(n, r); s.write(JSON.stringify({ t: 'act', id, args, rid: n }) + '\n'); setTimeout(() => r({ ok: false, err: 'timeout' }), 15000); });
const diag = async () => (await act('diag')).data;
const J = x => JSON.stringify(x);
async function toggle(id, keys, on = true, ms = 700) {
  keys = [].concat(keys);
  const a = await diag(); set(id, on); await sleep(ms); const b = await diag();
  const off = typeof on === 'boolean' ? !on : hello.state[id]; set(id, off); await sleep(ms); const c = await diag();
  const pick = d => keys.map(k => J(d[k])).join(',');
  const changed = pick(a) !== pick(b), restored = pick(a) === pick(c);
  console.log(`${changed ? (restored ? 'OK   ' : 'RESTE') : 'AUCUN'} ${id.padEnd(16)} ${pick(a)} -> ${pick(b)} -> ${pick(c)}`);
}
console.log(J(await diag()));
await act('heal');
// Dégâts avec et sans invincibilité
let h = (await act('diag.hit', { v: 15 })).data.hp; await sleep(400); console.log('sans god, après 15 dégâts :', h, (await diag()).hp);
set('god', true); await sleep(300); await act('diag.hit', { v: 30 }); await sleep(300); console.log('avec god, après 30 dégâts :', (await diag()).hp);
set('god', false); await act('heal');
await toggle('stamina', 'energy');
await toggle('warm', ['body', 'cold'], true, 1500);
await toggle('speed', ['walk', 'run'], 3); await toggle('jump', 'jump', 4); await toggle('swim', 'swim', 3); await toggle('gravity', 'gravity', 0.5);
await toggle('nofall', 'fallDmg'); await toggle('ghost', 'ghost'); await toggle('fly', ['kinematic', 'fpcEnabled']);
await toggle('melee', 'axeDmg', 5); await toggle('swing', 'axeSwing', 2); await toggle('gun', 'bulletDmg', 5); await toggle('oneHitTree', 'oneHitTree');
await toggle('stack', 'rope', 10);
await toggle('instantBuild', 'instantBuild'); await toggle('infMaterials', 'infMaterials'); await toggle('infLogs', 'infLogs'); await toggle('noCuttings', 'noCuttings');
await toggle('aiFreeze', 'aiPaused'); await toggle('aiOff', 'aiDisabled'); await toggle('aiSpeed', 'aiSpeed', 0.3); await toggle('aiAnger', 'anger', 7);
await toggle('gameSpeed', 'timeScale', 2); await toggle('timeSpeed', 'timeSpeed', 5); await toggle('lockTime', 'timeLocked');
await toggle('wind', 'wind', 0.9, 1500); await toggle('fov', 'fov', 30, 1500); await toggle('noGrass', 'grass');
await toggle('kv.speed', 'kv', 3); await toggle('kv.jump', 'kv', 3); await toggle('cart.speed', 'cart', 3); await toggle('glider.speed', 'glider', 3); await toggle('raft.speed', 'raft', 3);
// Armes
await act('items.equip', { id: 355 }); await sleep(4000);
let d = await diag(); console.log('en main', d.heldItem, d.ammo, d.fireDelay);
console.log('retrait 3 balles', J(await act('diag.ammo', { n: 3 }))); await sleep(400); console.log('sans option :', (await diag()).ammo);
set('ammo', true); await sleep(500); console.log('munitions infinies :', (await diag()).ammo); set('ammo', false);
await toggle('rapid', 'fireDelay');
// Monde
for (const w of ['light', 'heavy', 'cloud', 'clear']) { const r = await act('weather', { w }); await sleep(1200); console.log('météo', w, r.ok || r.err, (await diag()).rain); }
for (const q of [3, 0, 1, 2]) { const r = await act('season', { s: q }); await sleep(1500); console.log('saison', q, r.ok || r.err, (await diag()).season); }
await act('time.set', { h: 22.5 }); await sleep(800); console.log('heure 22.5 ->', (await diag()).hour); await act('time.set', { h: 12 });
await act('time.day', { day: 9 }); await sleep(800); console.log('jour 9 ->', tick.day);
// Téléport
const p0 = { ...tick }; console.log('tp.look', J(await act('tp.look'))); await sleep(2500); console.log('  déplacement', Math.hypot(tick.x - p0.x, tick.z - p0.z).toFixed(1), 'm');
await act('tp.back'); await sleep(2000); console.log('  retour écart', Math.hypot(tick.x - p0.x, tick.z - p0.z).toFixed(1));
set('god', true);
console.log('tp carte', J(await act('tp', { x: -450, z: 700 }))); await sleep(6000); console.log('  arrivé', tick.x.toFixed(0), tick.y.toFixed(0), tick.z.toFixed(0), 'grotte', tick.cave);
// Compagnons
for (const a of ['kelvin.here', 'kelvin.heal', 'kelvin.revive']) console.log(a, J(await act(a)).slice(0, 120));
await sleep(1500);
const places = (await act('tp.places')).data; console.log(places.map(q => q.name).join(' | '));
// Créatures
console.log('spawn', J(await act('ai.spawn', { id: 33, n: 3 }))); await sleep(2500); console.log('actifs', (await diag()).actors);
console.log('kill animal', J(await act('ai.kill', { radius: 60, kind: 'animal' })));
console.log('spawn cannibale', J(await act('ai.spawn', { id: 14, n: 1 }))); await sleep(2500); console.log('kill', J(await act('ai.kill', { radius: 60 })));
for (const [a, g] of [['trees.cut', { radius: 20 }], ['bushes.clear', { radius: 20 }], ['objects.break', { radius: 10 }], ['doors.open', { radius: 15 }], ['trees.regrow', {}], ['ai.clearDead', {}], ['ai.burn', { radius: 10 }], ['ai.shock', { radius: 10 }], ['pickups.clear', { radius: 5 }], ['items.spawn', { id: 392, n: 2 }], ['items.refill', {}], ['items.fillOwned', {}], ['strength', { level: 25 }], ['clean', {}], ['event.retreat', {}], ['event.run', { e: 'Muddy' }], ['event.clear', {}], ['cart.here', {}], ['finishBlueprints', { radius: 25 }], ['tp.surface', {}], ['tp.step', { d: 3 }], ['virginia.spawn', {}], ['esp.setItem', { id: 392 }]]) { const r = await act(a, g); await sleep(500); console.log(r.ok ? 'OK   ' : 'ECHEC', a, r.ok ? J(r.data ?? '') : r.err); }
console.log('erreurs', J((await diag()).erreurs));
set('god', true);
s.end(); process.exit(0);
