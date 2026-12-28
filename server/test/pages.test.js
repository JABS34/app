import assert from 'node:assert/strict';
import { test } from 'node:test';
import { build, missing, read } from '../../tools/legal/pages.js';

const owner = { name: 'Una <Persona>', address: 'Calle Uno 1', country: 'Ecuador', mail: 'hola@ejemplo.com', date: '1 de febrero de 2027', reviewedBy: 'Otra Persona' };
const all = { google: true, ads: true, shop: true }, none = { google: false, ads: false, shop: false };

test('the pages are not written while nobody answers for the app', () => {
  assert.deepEqual(missing({}), ['name', 'address', 'country', 'mail', 'date', 'reviewedBy']);
  assert.throws(() => build({ owner: { ...owner, mail: 'hola' }, has: all, clientId: '1' }), /still needs: mail/);
  assert.match(build({ owner: {}, has: none, clientId: '', draft: true })['privacidad.html'], /Borrador sin publicar/);
});

test('every page has its text, without blanks, marks nor code of others', () => {
  for (const has of [all, none]) {
    const files = build({ owner, has, clientId: '123-a.apps.googleusercontent.com' });
    for (const id of ['privacidad', 'terminos', 'reembolsos', 'licencia', 'borrar-cuenta']) {
      const page = files[id + '.html'];
      assert.match(page, /<h1>[^<]+<\/h1>/);
      assert.equal((page.match(/<ul>/g) ?? []).length, (page.match(/<\/ul>/g) ?? []).length);
      assert.doesNotMatch(page, /por completar|\{[a-z]+\}|\[!?(tienda|google|anuncios|red)\]|<Persona>/);
    }
    assert.match(files['privacidad.html'], /Una &lt;Persona&gt;/);
  }
});

test('an account can be deleted from the web, and only when there are accounts', () => {
  const with_ = build({ owner, has: all, clientId: '123-a.apps.googleusercontent.com' }), without = build({ owner, has: none, clientId: '' });
  assert.match(with_['borrar-cuenta.html'], /data-client="123-a\.apps\.googleusercontent\.com"/);
  assert.match(with_['borrar.js'], /"action":"forget"/);
  assert.doesNotMatch(with_['privacidad.html'], /<script/);
  assert.equal(without['borrar.js'], undefined);
  assert.doesNotMatch(without['borrar-cuenta.html'], /<script/);
});

test('a mistake in a text is not silent', () => {
  assert.throws(() => read('[nada] hola', owner, all));
  assert.throws(() => read('hola {otra}', owner, all));
});
