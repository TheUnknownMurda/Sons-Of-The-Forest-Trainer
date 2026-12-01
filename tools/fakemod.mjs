// Faux mod : imite le jeu derrière le canal local pour essayer l'application sans lancer le jeu.
//   node tools/fakemod.mjs [items.json] [places.json]      puis      dist\SonsOfTheForestTrainer.exe --mock
import net from 'node:net';
import fs from 'node:fs';
import vm from 'node:vm';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const ctx = { window: {} }; vm.runInNewContext(fs.readFileSync(path.join(here, '../src/SonsOfTheForestTrainer.App/ui/catalog.js'), 'utf8'), ctx);
const rows = ctx.window.CATALOG.flatMap(p => (p.groups || []).flatMap(g => g.rows));
const load = (f, d) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch { return d; } };
const items = load(process.argv[2], []), places = load(process.argv[3], []);
const state = {}; rows.forEach(r => { if (r.t === 'toggle') state[r.id] = false; if (r.t === 'slider') state[r.id] = r.def; });
Object.assign(state, { god: true, speed: 1.6, 'esp.enemy': true });
const K = [['Brute', 'cannibal'], ['Danny', 'cannibal'], ['Cerf', 'animal'], ['Lapin', 'animal'], ['Bébé mutant', 'creepy'], ['Jumeaux', 'creepy']];
const actors = Array.from({ length: 240 }, (_, i) => ({ i, n: K[i % 6][0], k: K[i % 6][1], x: Math.round(Math.sin(i * 7.3) * 1650), z: Math.round(Math.cos(i * 13.7) * 1650), y: 80, on: i < 9 }));
actors.push({ i: 900, n: 'Kelvin', k: 'friend', x: -420, z: 660, y: 100, on: true });
const stats = (h, e, w, f) => ({ dead: false, d: 1304, stats: { HealthStat: { v: h, max: 100 }, EnergyStat: { v: e, max: 100 }, HydrationStat: { v: w, max: 100 }, FullnessStat: { v: f, max: 100 } } });
net.createServer(s => {
  let buf = '', t = 0, want = false;
  const send = o => s.write(JSON.stringify(o) + '\n');
  const hello = () => send({ t: 'hello', ver: '1.0.0', game: 'faux', features: Object.keys(state), actions: [...rows.filter(r => r.t === 'action' || r.t === 'set').map(r => r.id), 'items.list'], state, hotkeys: {}, options: {}, inWorld: true });
  hello();
  const a = setInterval(() => { t++; send({ t: 'tick', hp: .86, st: .4 + .3 * Math.sin(t / 9), food: .62, water: .34, rest: .7, temp: 20, str: 24, x: -450 + t * .2, y: 100, z: 700 + t * .15, yaw: t % 360, day: 14, hour: (9.4 + t / 300) % 24, season: 2, cave: false }); }, 200);
  const b = setInterval(() => send({ t: 'actors', list: want ? actors : null, players: [], host: true, mp: false }), 1000);
  s.setEncoding('utf8'); s.on('error', () => {}); s.on('close', () => { clearInterval(a); clearInterval(b); console.log('client parti'); });
  s.on('data', d => {
    buf += d; let i;
    while ((i = buf.indexOf('\n')) >= 0) {
      const m = JSON.parse(buf.slice(0, i)); buf = buf.slice(i + 1);
      if (m.t !== 'set') console.log('<', JSON.stringify(m).slice(0, 110));
      if (m.t === 'hello') hello();
      if (m.t === 'sub') want = m.actors;
      if (m.t === 'set') { state[m.id] = m.value; send({ t: 'state', id: m.id, value: m.value }); }
      if (m.t === 'act') {
        const D = { 'items.list': items, 'items.counts': { 362: 240, 392: 12, 356: 1, 367: 1, 415: 35 }, 'tp.places': places, 'tp.vehicles': [], 'kelvin.stats': stats(82, 60, 45, 90), 'virginia.stats': stats(100, 30, 75, 20), 'event.list': ['Muddy', 'Holey'], 'ai.types': [{ id: 14, name: 'Danny', kind: 'cannibal' }], 'diff.get': { health: 'normal' }, 'console.list': ['additem', 'godmode'], 'items.add': { added: m.args?.n, total: 99 } };
        send({ t: 'res', rid: m.rid, id: m.id, ok: true, data: D[m.id] ?? null });
      }
    }
  });
}).listen('//./pipe/SonsOfTheForestTrainer.v1', () => console.log('faux mod prêt'));
