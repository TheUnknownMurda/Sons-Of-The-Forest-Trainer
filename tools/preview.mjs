// Aperçu de l'interface dans un navigateur, avec un faux jeu. Usage : node tools/preview.mjs
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const ui = path.join(here, '..', 'src', 'SonsOfTheForestTrainer.App', 'ui');
const T = { '.html': 'text/html', '.css': 'text/css', '.js': 'text/javascript', '.png': 'image/png' };
http.createServer((q, r) => {
  let f = decodeURIComponent(new URL(q.url, 'http://x').pathname);
  if (f === '/') f = '/index.html';
  const full = f === '/mock.js' ? path.join(here, 'mock.js') : path.join(ui, path.normalize(f));
  if (!full.startsWith(ui) && f !== '/mock.js') { r.writeHead(403).end(); return; }
  fs.readFile(full, (e, b) => {
    if (e) { r.writeHead(404).end(); return; }
    if (f === '/index.html') b = Buffer.from(b.toString().replace('<script src="bridge.js">', '<script src="mock.js"></script><script src="bridge.js">'));
    r.writeHead(200, { 'content-type': T[path.extname(full)] || 'text/plain', 'cache-control': 'no-store' }).end(b);
  });
}).listen(4173, '127.0.0.1', () => console.log('http://localhost:4173'));
