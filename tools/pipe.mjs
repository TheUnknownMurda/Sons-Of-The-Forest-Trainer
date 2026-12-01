// Outil de test : pilote le mod directement par le canal local.
// Usage : node tools/pipe.mjs '<json>' ['<json>' …]  — chaque message attend sa réponse.
import net from 'node:net';
const msgs = process.argv.slice(2).map(s => JSON.parse(s));
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1');
let buf = '', rid = 1; const waits = new Map();
const seen = {};
s.setEncoding('utf8');
s.on('error', e => { console.log('ERR', e.message); process.exit(1); });
s.on('data', d => {
  buf += d; let i;
  while ((i = buf.indexOf('\n')) >= 0) {
    const l = buf.slice(0, i); buf = buf.slice(i + 1);
    if (!l) continue;
    const m = JSON.parse(l);
    seen[m.t] = m;
    if (m.t === 'res' && waits.has(m.rid)) { waits.get(m.rid)(m); waits.delete(m.rid); }
    else if (m.t === 'toast' || m.t === 'state') console.log(l.slice(0, 400));
  }
});
const sleep = ms => new Promise(r => setTimeout(r, ms));
await sleep(700);
for (const m of msgs) {
  if (m.wait) { await sleep(m.wait); continue; }
  if (m.show) { const v = seen[m.show]; console.log(m.show, JSON.stringify(v)?.slice(0, m.max || 1500)); continue; }
  if (m.save) { (await import('node:fs')).writeFileSync(m.save, JSON.stringify(seen[m.what] ?? null, null, 1)); continue; }
  if (m.t === 'act') {
    const id = rid++;
    const p = new Promise(r => { waits.set(id, r); setTimeout(() => r({ ok: false, err: 'timeout' }), 20000); });
    s.write(JSON.stringify({ ...m, rid: id }) + '\n');
    const r = await p;
    if (m.out) (await import('node:fs')).writeFileSync(m.out, JSON.stringify(r.data, null, 1));
    console.log(m.id, r.ok ? 'OK' : 'ECHEC ' + r.err, m.out ? '→ ' + m.out : JSON.stringify(r.data ?? null).slice(0, m.max || 500));
  } else { s.write(JSON.stringify(m) + '\n'); await sleep(250); }
}
s.end(); process.exit(0);
