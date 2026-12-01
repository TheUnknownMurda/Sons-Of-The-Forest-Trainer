// Communication : page ⇄ application Windows ⇄ mod en jeu.
(() => {
  const wv = window.chrome && window.chrome.webview;
  const waits = new Map();
  let rid = 1;
  const listeners = [];
  const emit = (from, m) => listeners.forEach(f => f(from, m));

  function settle(m) {
    const w = waits.get(m.rid);
    if (!w) return;
    waits.delete(m.rid);
    clearTimeout(w.to);
    m.ok ? w.ok(m.data) : w.ko(new Error(m.err || 'Échec'));
  }
  function wait(send, ms, what) {
    const id = rid++;
    return new Promise((ok, ko) => {
      const to = setTimeout(() => { waits.delete(id); ko(new Error(what)); }, ms);
      waits.set(id, { ok, ko, to });
      send(id);
    });
  }

  if (wv) wv.addEventListener('message', e => {
    const d = e.data;
    if (d.from === 'mod') { if (d.m.t === 'res' && d.m.rid) settle(d.m); emit('mod', d.m); }
    else { if (d.t === 'res') settle(d); emit('host', d); }
  });

  const post = o => wv ? wv.postMessage(o) : window.MOCK && window.MOCK(o, (from, m) => {
    if (m.t === 'res' && m.rid) settle(m);
    emit(from, m);
  });

  window.Bridge = {
    real: !!wv,
    on: f => listeners.push(f),
    host: (c, o = {}) => wait(id => post({ c, rid: id, ...o }), c === 'redloader' ? 960000 : 60000, 'Pas de réponse de l’application.'),
    hostSend: (c, o = {}) => post({ c, ...o }),
    set: (id, value) => post({ c: 'mod', m: { t: 'set', id, value } }),
    act: (id, args = {}) => wait(r => post({ c: 'mod', m: { t: 'act', id, args, rid: r } }), 15000, 'Le jeu ne répond pas.'),
    raw: m => post({ c: 'mod', m })
  };
})();
