// node tools/legal/pages.js [--draft] [folder]
// Writes the web pages that Google Play asks for (privacy, conditions, refunds, licence and deleting the account) from the
// same texts that the app shows. Without --draft it refuses while the owner has not said who answers for BERNEOX.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url)), ROOT = join(HERE, '../..'), ASSETS = join(ROOT, 'BERNEOXGame/Assets/Resources/BERNEOX');
const BLANK = '(por completar)';
const DOCUMENTS = [['privacidad', 'Privacidad'], ['terminos', 'Condiciones de uso'], ['reembolsos', 'Compras y devoluciones'], ['licencia', 'Licencia de la aplicación'], ['borrar-cuenta', 'Borrar tu cuenta']];

const readJson = file => { try { return JSON.parse(readFileSync(file, 'utf8')); } catch (error) { if (error.code === 'ENOENT') return {}; throw error; } };
const escape = text => text.replace(/[&<>"']/g, letter => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[letter]);

/** What is still blank. The same rule as LegalOwner.Missing in the app. */
export const missing = owner => ['name', 'address', 'country', 'mail', 'date', 'reviewedBy'].filter(key =>
  key === 'mail' ? !/^[^\s@]+@[^\s@]+\.[^\s@.]+$/.test(owner.mail ?? '') : !(owner[key] ?? '').trim());

/** The same reading as LegalTexts.Read in the app. */
export function read(text, owner, has) {
  const marks = { google: has.google, anuncios: has.ads, tienda: has.shop, linea: has.duels, servidor: has.shop || has.duels, red: has.ads || has.shop || has.duels };
  const blanks = { nombre: owner.name, direccion: owner.address, pais: owner.country, correo: owner.mail, fecha: owner.date };
  const parts = [];
  for (const raw of text.split('\n')) {
    let line = raw.trim();
    const mark = /^\[(!?)([^\]]*)\]\s*(.*)$/.exec(line);
    if (mark) {
      if (!(mark[2] in marks)) throw new Error('Nobody knows the mark ' + mark[2]);
      if (Boolean(marks[mark[2]]) === Boolean(mark[1])) continue;
      line = mark[3];
    }
    if (!line) continue;
    line = line.replace(/\{([^}]*)\}/g, (_, name) => {
      if (!(name in blanks)) throw new Error('Nobody knows the blank ' + name);
      return blanks[name]?.trim() || BLANK;
    });
    const kind = /^(#{1,2}|-) /.exec(line)?.[1];
    parts.push({ kind: kind === '#' ? 'h1' : kind === '##' ? 'h2' : kind === '-' ? 'li' : 'p', text: kind ? line.slice(kind.length + 1) : line });
  }
  return parts;
}

const body = parts => parts.map((part, i) => (part.kind === 'li' && parts[i - 1]?.kind !== 'li' ? '<ul>\n' : '')
  + `<${part.kind}>${escape(part.text)}</${part.kind}>\n` + (part.kind === 'li' && parts[i + 1]?.kind !== 'li' ? '</ul>\n' : '')).join('');

const page = (id, title, content, script = '') => `<!doctype html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${escape(title)} · BERNEOX</title>
<link rel="stylesheet" href="estilo.css">${script}
</head>
<body>
<header><strong>BERNEOX</strong><nav>${DOCUMENTS.map(([other, name]) => other === id ? `<span aria-current="page">${escape(name)}</span>` : `<a href="${other}.html">${escape(name)}</a>`).join('')}</nav></header>
<main>
${content}</main>
</body>
</html>
`;

const STYLE = `:root{color-scheme:dark;--night:#140f0b;--mist:#f1e8d8;--link:#e58a62}
*{box-sizing:border-box}
body{margin:0;background:var(--night);color:var(--mist);font:1.125rem/1.6 system-ui,sans-serif}
header,main{max-width:42rem;margin:0 auto;padding:1.25rem}
header{border-bottom:1px solid #3a2f26}
header strong{font-size:1.25rem}
nav{display:flex;flex-wrap:wrap;gap:.25rem 1.25rem;margin-top:.5rem;font-size:1rem}
nav a,nav span{padding:.5rem 0}
a{color:var(--link)}
h1{font-size:2rem;line-height:1.2;text-wrap:balance}
h2{font-size:1.35rem;line-height:1.3;margin:2.25rem 0 .5rem}
p,li{text-wrap:pretty}
ul{padding-left:1.25rem}
li{margin:.4rem 0}
.draft{background:#2a2018;border-radius:.75rem;padding:1rem}
button{font:inherit;font-weight:600;background:#d0683f;color:var(--night);border:0;border-radius:.75rem;padding:.9rem 1.5rem;min-height:3rem;width:100%;cursor:pointer}
button[disabled]{opacity:.5;cursor:default}
:focus-visible{outline:3px solid var(--mist);outline-offset:3px}
[hidden]{display:none}
`;

/** The page asks Google who it is and then tells the server, through its own address, to forget that account. */
const forgetting = clientId => `<section id="borrar">
<div id="google"></div>
<button id="si" type="button" hidden>Borrar mi cuenta para siempre</button>
<p id="nota" role="status"></p>
</section>
<script src="borrar.js" data-client="${escape(clientId)}"></script>
`;

const FORGET = `'use strict';
const here = document.currentScript, button = document.getElementById('si'), note = document.getElementById('nota');
let token = null;
window.onGoogleLibraryLoad = () => {
  google.accounts.id.initialize({ client_id: here.dataset.client, callback: answer => {
    token = answer.credential;
    button.hidden = false;
    note.textContent = 'Has entrado. Si pulsas el botón, tu cuenta de BERNEOX se borra y no se puede recuperar.';
  } });
  google.accounts.id.renderButton(document.getElementById('google'), { theme: 'filled_black', size: 'large', text: 'continue_with', locale: 'es' });
};
button.addEventListener('click', async () => {
  button.disabled = true;
  note.textContent = 'Borrando…';
  let done = false;
  try {
    done = (await fetch('/cuenta', { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + token }, body: '{"action":"forget"}' })).ok;
  } catch { /* without a connection */ }
  button.hidden = done;
  button.disabled = false;
  note.textContent = done ? 'Tu cuenta de BERNEOX se ha borrado.' : 'No se ha podido borrar. Vuelve a entrar con Google e inténtalo otra vez.';
});
`;

export function build({ owner, has, clientId, draft }) {
  const blanks = missing(owner), files = { 'estilo.css': STYLE };
  if (blanks.length && !draft) throw new Error('owner.json still needs: ' + blanks.join(', '));
  const warning = blanks.length ? '<p class="draft">Borrador sin publicar: falta completar quién responde de BERNEOX.</p>\n' : '';
  for (const [id, title] of DOCUMENTS) {
    // Without a shop there are no accounts anywhere, so there is nothing to delete from here.
    const isForget = id === 'borrar-cuenta', works = isForget && has.shop;
    const text = readFileSync(isForget ? join(HERE, id + '.txt') : join(ASSETS, 'Legal', id + '.txt'), 'utf8');
    files[id + '.html'] = page(id, title, warning + body(read(text, owner, has)) + (works ? forgetting(clientId) : isForget ? '<p>Ahora mismo BERNEOX no guarda cuentas en ningún servidor, así que no hay nada que borrar.</p>\n' : ''),
      works ? '\n<script src="https://accounts.google.com/gsi/client" async></script>' : '');
    if (works) files['borrar.js'] = FORGET;
  }
  files['index.html'] = files['privacidad.html'];
  return files;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2), draft = args.includes('--draft'), folder = args.find(arg => !arg.startsWith('--')) ?? join(ROOT, 'server/public');
  const store = readJson(join(ASSETS, 'Store/store.json')), clientId = readJson(join(ASSETS, 'Account/google.json')).webClientId ?? '';
  try {
    const files = build({ owner: readJson(join(ASSETS, 'Legal/owner.json')), clientId, draft, has: { google: Boolean(clientId), ads: Boolean(store.adMobApplication && store.rewardedAd), shop: Boolean(store.server && clientId), duels: Boolean(store.duels) } });
    mkdirSync(folder, { recursive: true });
    for (const [name, text] of Object.entries(files)) writeFileSync(join(folder, name), text);
    console.log(Object.keys(files).length + ' files in ' + folder);
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
