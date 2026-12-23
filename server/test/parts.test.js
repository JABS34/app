// The small parts of the server, one by one.
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { test } from 'node:test';
import { trace } from '@opentelemetry/api';
import { OAuth2Client } from 'google-auth-library';
import { CERTIFICATES, createIdentity, createPlay } from '../src/google.js';
import { createQueue } from '../src/jobs.js';
import { createLimit } from '../src/limit.js';
import { Refusal } from '../src/tickets.js';
import { timed, watch } from '../src/traces.js';

const wait = milliseconds => new Promise(done => setTimeout(done, milliseconds));

test('calls are counted for each account and each minute', () => {
  let now = 1_000_000_000;
  const allow = createLimit(3, () => now);
  assert.deepEqual([allow('a'), allow('a'), allow('a'), allow('a'), allow('b')], [true, true, true, false, true]);
  now += 60_000;
  assert.equal(allow('a'), true);
});

test('the certificates of Google are asked once for all that come together', async () => {
  let asked = 0, fails = false;
  const identity = createIdentity('berneox', {
    issuers: ['accounts.google.com'],
    async getFederatedSignonCertsAsync() { asked++; await wait(10); if (fails) throw new Error('no answer'); return { certs: { key: 'x' } }; },
    async verifySignedJwtWithCertsAsync(token, certs, audience, issuers) {
      assert.deepEqual([certs, audience, issuers], [{ key: 'x' }, 'berneox', ['accounts.google.com']]);
      if (token !== 'good') throw new Error('Invalid token signature');
      return { getPayload: () => ({ sub: '42' }) };
    }
  });
  assert.deepEqual(await Promise.all([identity('good'), identity('bad'), identity('good')]), ['42', null, '42']);
  assert.equal(asked, 1);
  // That Google does not answer is not the same as a false player.
  fails = true;
  await assert.rejects(identity('good'), /no answer/);
  fails = false;
  assert.equal(await identity('good'), '42');
});

test('Google Play is asked with a limit of time, and what it does not know is not an error', async () => {
  const requests = [];
  let status = 0;
  const play = createPlay('com.berneox.app', { async request(options) {
    requests.push(options);
    if (status) throw Object.assign(new Error('answer ' + status), { response: { status } });
    return { data: { orderId: 'GPA.1' } };
  } });
  assert.deepEqual(await play.purchase('a/b'), { orderId: 'GPA.1' });
  assert.match(requests[0].url, /applications\/com\.berneox\.app\/purchases\/productsv2\/tokens\/a%2Fb$/);
  assert.ok(requests.every(each => each.timeout > 0));
  for (status of [400, 404, 410]) assert.deepEqual([await play.purchase('x'), await play.consume('billetes_5', 'x')], [null, null]);
  for (status of [401, 429, 500]) await assert.rejects(play.consume('billetes_5', 'x'), { response: { status } });
});

test('each job goes to its own queue, next to the server', async () => {
  const sent = [];
  let opened = 0;
  const queue = createQueue({ taskQueue: name => (opened++, { enqueue: async data => { sent.push([name, data]); } }) }, 'europe-west1');
  await Promise.all([queue.add('finish', { key: 'a' }), queue.add('finish', { key: 'b' }), queue.add('another', { key: 'c' })]);
  assert.deepEqual(sent, [['locations/europe-west1/functions/finish', { key: 'a' }], ['locations/europe-west1/functions/finish', { key: 'b' }], ['locations/europe-west1/functions/another', { key: 'c' }]]);
  assert.equal(opened, 2);
});

test('nobody waits long for a queue that does not answer', async () => {
  const queue = createQueue({ taskQueue: () => ({ enqueue: () => new Promise(() => {}) }) }, 'europe-west1', 20);
  await assert.rejects(queue.add('finish', {}), { code: 'late' });
});

test('one cut with Google does not stop everybody from entering', async () => {
  const deaf = createServer(() => {});
  await new Promise(ready => deaf.listen(0, '127.0.0.1', ready));
  const url = `http://127.0.0.1:${deaf.address().port}/`;
  const client = new OAuth2Client({ ...CERTIFICATES, transporterOptions: { timeout: 40 }, endpoints: { oauth2FederatedSignonPemCertsUrl: url, oauth2FederatedSignonJwkCertsUrl: url } });
  await assert.rejects(createIdentity('berneox', client)('a.b.c'));
  assert.ok(CERTIFICATES.transporterOptions.timeout <= 5000);
  deaf.closeAllConnections();
  deaf.close();
});

test('only slow or failed requests are written, with their steps and without anything of the player', async () => {
  const lines = [];
  watch({ slow: 40, write: line => lines.push(JSON.parse(line)) });
  await timed('request', async () => { await timed('settle', async () => {}); });
  await assert.rejects(timed('request', async () => { throw new Refusal(401, 'account'); }), { status: 401 });
  assert.equal(lines.length, 0);
  await Promise.all([
    timed('request', async () => { await timed('identity', async () => {}); await timed('credit', () => wait(60)); }),
    timed('request', () => timed('settle', () => wait(1)))
  ]);
  assert.equal(lines.length, 1);
  assert.deepEqual([lines[0].severity, lines[0].message, lines[0].steps.map(step => step.name)], ['WARNING', 'slow request', ['identity', 'credit', 'request']]);
  assert.ok(lines[0].steps[1].ms >= 55 && lines[0].ms >= 55);
  await assert.rejects(timed('request', () => timed('google-play', async () => { throw new Error('the token abc123 failed'); })));
  assert.deepEqual([lines[1].severity, lines[1].error], ['ERROR', 'Error']);
  // The errors of Google also have a status, and they are not an answer for the player.
  await assert.rejects(timed('finish', async () => { throw Object.assign(new Error('forbidden'), { status: 403, code: 403 }); }));
  assert.deepEqual([lines[2].name, lines[2].error], ['finish', '403']);
  assert.ok(!JSON.stringify(lines).includes('abc123'));
  // What the data base calls a failure can be an answer here, and it carries names of accounts and payments.
  await timed('request', () => trace.getTracer('of the data base').startActiveSpan('commit', async span => {
    span.setStatus({ code: 2, message: 'ALREADY_EXISTS: /purchases/xyz789' });
    span.end();
  }));
  assert.equal(lines.length, 3);
});
