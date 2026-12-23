// The small parts of the server, one by one.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { createIdentity, createPlay } from '../src/google.js';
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
  await Promise.all([queue.add('finish', { product: 'a' }), queue.add('finish', { product: 'b' }), queue.add('erase', { owner: 'c' })]);
  assert.deepEqual(sent, [['locations/europe-west1/functions/finish', { product: 'a' }], ['locations/europe-west1/functions/finish', { product: 'b' }], ['locations/europe-west1/functions/erase', { owner: 'c' }]]);
  assert.equal(opened, 2);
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
  assert.ok(!JSON.stringify(lines).includes('abc123'));
});
