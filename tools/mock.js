// Faux jeu pour l'aperçu.
(() => {
  const rows = CATALOG.flatMap(p => (p.groups || []).flatMap(g => g.rows));
  const state = { stack: 1 };
  rows.forEach(r => { if (r.t === 'toggle') state[r.id] = false; if (r.t === 'slider') state[r.id] = r.def; });
  const items = [['Hache moderne', 36864], ['Katana', 4096], ['Pistolet', 4608], ['Fusil à pompe', 4608], ['Arc artisanal', 4608], ['Balles 9 mm', 32], ['Flèches', 32], ['Bûche', 4], ['Bâton', 4], ['Corde', 4], ['Ruban adhésif', 4], ['Tissu', 4], ['Ramen', 8], ['Médicaments', 8], ['Barre énergétique', 8], ['Armure technique', 16384], ['Veste d’hiver', 2], ['Pelle', 1], ['Lampe de poche', 1], ['Recycleur', 1], ['Deltaplane', 1], ['Carte d’accès VIP', 1024], ['Traceur GPS', 1], ['Grenade', 64]].map(([name, type], i) => ({ id: 350 + i, key: name, name, type, max: [1, 20, 60][i % 3], icon: false }));
  const actors = Array.from({ length: 70 }, (_, i) => ({ i, n: ['Brute', 'Cannibale costaud', 'Cerf', 'Lapin', 'Bébé mutant', 'Jumeaux'][i % 6], k: ['cannibal', 'cannibal', 'animal', 'animal', 'creepy', 'creepy'][i % 6], x: Math.sin(i * 7) * 1700, z: Math.cos(i * 13) * 1700, y: 80, dead: false }));
  actors.push({ i: 900, n: 'Kelvin', k: 'friend', x: -120, z: 260, y: 90 }, { i: 901, n: 'Virginia', k: 'friend', x: 60, z: 120, y: 90 });
  const places = ['A', 'B', 'C', 'D', 'F'].map((c, i) => ({ kind: 'cave', name: 'Grotte ' + c, x: Math.sin(i * 2) * 1100, y: 90, z: Math.cos(i * 2) * 1300 })).concat(['A', 'B', 'E'].map((c, i) => ({ kind: 'bunker', name: 'Bunker ' + c, x: Math.sin(i * 3 + 1) * 1400, y: 70, z: Math.cos(i * 3 + 1) * 900 })));
  const game = !location.search.includes('off');
  window.MOCK = (o, emit) => {
    const res = (from, rid, data, err) => setTimeout(() => emit(from, { t: 'res', rid, ok: !err, data, err }), 40);
    if (o.c === 'ready') {
      setTimeout(() => emit('host', { t: 'init', settings: {}, hotkey: 'F8', status: { game: 'C:\\Program Files (x86)\\Steam\\steamapps\\common\\Sons Of The Forest', version: '1.0.0', redloader: true, redVersion: '0.8.6', running: game, mod: game ? 'ok' : 'missing' } }), 20);
      if (!game) return;
      setTimeout(() => {
        emit('mod', { t: 'hello', features: Object.keys(state).filter(x => x !== 'freecam'), actions: rows.filter(r => r.t === 'action' || r.t === 'set').map(r => r.id), state: { ...state, god: true, speed: 1.6, ammo: true }, inWorld: true });
        let t = 0;
        setInterval(() => { t++; emit('mod', { t: 'tick', hp: .86, st: .4 + .3 * Math.sin(t / 9), food: .62, water: .34, rest: .7, temp: 36, str: 12, x: -80 + t * .4, y: 92, z: 210 + t * .3, yaw: t * 1.2 % 360, day: 14, hour: (9.4 + t / 120) % 24, season: 2 }); }, 200);
        emit('mod', { t: 'actors', list: actors, players: [], host: true, mp: false });
      }, 120);
      return;
    }
    if (o.c === 'mod') {
      const m = o.m;
      if (m.t === 'set') emit('mod', { t: 'state', id: m.id, value: m.value });
      if (m.t === 'act') {
        const d = { 'items.list': items, 'items.counts': { 350: 1, 355: 48, 357: 2 }, 'items.add': { added: m.args.n, total: m.args.n + 2 }, 'tp.places': places, 'tp.vehicles': places.slice(0, 3).map((q, i) => ({ ...q, kind: 'vehicle', name: 'Voiturette ' + (i + 1) })), 'console.list': ['additem', 'addallitems', 'godmode', 'goto', 'season', 'settimeofday', 'speedyrun', 'superjump'], 'ai.types': [{ id: 14, name: 'Danny', kind: 'cannibal' }, { id: 18, name: 'Baby', kind: 'creepy' }, { id: 33, name: 'Deer', kind: 'animal' }], 'kelvin.stats': { dead: false, d: 12, stats: { HealthStat: { v: 82, max: 100 }, EnergyStat: { v: 60, max: 100 }, HydrationStat: { v: 45, max: 100 }, FullnessStat: { v: 90, max: 100 } } }, 'virginia.stats': { dead: false, d: 1304, stats: { HealthStat: { v: 100, max: 100 }, EnergyStat: { v: 30, max: 100 }, HydrationStat: { v: 75, max: 100 }, FullnessStat: { v: 20, max: 100 } } }, 'diff.get': { health: 'normal', damage: 'low', armour: 'normal', aggression: 'high', parties: 'normal', animals: 'normal', enemies: 'on', pauseInv: 'off', singleUse: 'off', traps: 'on' }, 'event.list': ['Muddy', 'Holey', 'Torch Party'], 'items.find': { count: 3, list: places.slice(0, 3) } }[m.id];
        res('mod', m.rid, d === undefined ? null : d);
      }
      return;
    }
    const h = { mods: [['AutoSaver', '1.1.0', 'Franky'], ['GraphicsPlus', '1.0.0', 'AE'], ['Sorter', '1.0.2', 'Toni Macaroni'], ['CustomStacks', '1.0', '']].map(([n, v, a], i) => ({ file: n, name: n, version: v, author: a, desc: 'Description du mod', on: i < 3, self: false })), backups: [{ name: '2026-11-30_20-10-00_avant-grotte.zip', size: 41e6, date: Date.now() }], hotkey: o.key };
    if (o.rid) res('host', o.rid, h[o.c] ?? { mod: 'ok' });
  };
})();
