// Active puis coupe chaque option et relève les erreurs. Usage : node tools/sweep.mjs [exclusions…]
import net from 'node:net';
const skip = new Set(['creative', 'dmgPlayer', ...process.argv.slice(2)]);
const s = net.connect('//./pipe/SonsOfTheForestTrainer.v1'); s.setEncoding('utf8');
let buf = '', hello; const toasts = [];
s.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (!l) continue; const m = JSON.parse(l); if (m.t === 'hello') hello = m; if (m.t === 'toast') toasts.push(m.msg); } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
while (!hello) await sleep(100);
const set = (id, value) => s.write(JSON.stringify({ t: 'set', id, value }) + '\n');
set('god', true);
for (const id of hello.features) {
  if (skip.has(id)) continue;
  const v = hello.state[id];
  console.log('>', id);
  if (typeof v === 'boolean') { set(id, true); await sleep(900); if (id !== 'god') set(id, false); }
  else if (typeof v === 'number') { set(id, v < 0 ? 1 : v === 0 ? 5 : v * 1.5); await sleep(500); set(id, v); }
  await sleep(150);
}
console.log('TOASTS', toasts); s.end(); process.exit(0);
