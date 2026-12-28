import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { after, beforeEach, test } from 'node:test';
import { MOST_CALLS, PRODUCTS, SEASON, ownerOf } from '../src/tickets.js';
import { pretendServer } from './pretend.js';

const one = ownerOf('number-of-player-1'), two = ownerOf('number-of-player-2');
const paid = 'token-of-a-purchase.AO-J1Oz_1';
let here;
beforeEach(async () => {
  await here?.close();
  here = await pretendServer();
});
after(() => here.close());

test('whoever has bought nothing has nothing, and leaves no trace', async () => {
  const { status, body } = await here.ask('player-1', { action: 'balance', spent: 4 });
  assert.equal(status, 200);
  assert.deepEqual(body, { owner: one, account: one, bought: 0, spent: 0, passes: {} });
  assert.equal(here.store.accounts.size, 0);
});

test('a payment is added once, however many times it is sent', async () => {
  here.play.pay(paid, one, 'billetes_15');
  const { account, ...first } = (await here.ask('player-1', { action: 'buy', purchase: paid, spent: 0 })).body;
  assert.deepEqual(first, { owner: one, bought: 15, spent: 0, passes: {} });
  assert.deepEqual((await here.ask('player-1', { action: 'buy', purchase: paid, account, spent: 2 })).body, { owner: one, account, bought: 15, spent: 2, passes: {} });
  await Promise.all(Array.from({ length: 8 }, () => here.ask('player-1', { action: 'buy', purchase: paid, account, spent: 2 })));
  assert.deepEqual((await here.ask('player-1', { action: 'balance', account, spent: 2 })).body, { owner: one, account, bought: 15, spent: 2, passes: {} });
  await here.queue.finished();
  assert.ok(here.play.consumed.length > 0 && here.play.consumed.every(token => token === paid));
});

test('what was used is never given back, and never more than was bought', async () => {
  here.play.pay(paid, one, 'billetes_5');
  const { account } = (await here.ask('player-1', { action: 'buy', purchase: paid, spent: 0 })).body;
  const used = async spent => (await here.ask('player-1', { action: 'balance', account, spent })).body.spent;
  assert.deepEqual([await used(3), await used(1), await used(99)], [3, 3, 5]);
});

test('what one player has used is never taken from another one who enters on the same phone', async () => {
  here.play.pay(paid, one, 'billetes_40');
  here.play.pay('token-of-the-other-one-1', two, 'billetes_15');
  const first = (await here.ask('player-1', { action: 'buy', purchase: paid })).body;
  assert.equal((await here.ask('player-1', { action: 'balance', account: first.account, spent: 30 })).body.spent, 30);
  // The phone still has what the first one said when the second one enters, buys and opens the shop.
  const second = (await here.ask('player-2', { action: 'buy', purchase: 'token-of-the-other-one-1', account: first.account, spent: 30 })).body;
  assert.deepEqual([second.bought, second.spent], [15, 0]);
  assert.notEqual(second.account, first.account);
  assert.equal((await here.ask('player-2', { action: 'balance', account: first.account, spent: 30 })).body.spent, 0);
  // An app that does not say whose they are does not take anything away either.
  assert.equal((await here.ask('player-2', { action: 'balance', spent: 30 })).body.spent, 0);
});

test('an account made again after deleting it starts from nothing, whatever another phone remembers', async () => {
  here.play.pay(paid, one, 'billetes_15');
  const before = (await here.ask('player-1', { action: 'buy', purchase: paid })).body;
  await here.ask('player-1', { action: 'forget' });
  here.play.pay('token-after-coming-back-1', one, 'billetes_5');
  await here.ask('player-1', { action: 'buy', purchase: 'token-after-coming-back-1' });
  const { account, bought, spent } = (await here.ask('player-1', { action: 'balance', account: before.account, spent: 12 })).body;
  assert.deepEqual([bought, spent], [5, 0]);
  assert.notEqual(account, before.account);
});

test('whoever has played for years can still buy', async () => {
  here.play.pay(paid, one, 'pase_1');
  assert.deepEqual((await here.ask('player-1', { action: 'balance', points: 250_000 })).status, 200);
  assert.deepEqual((await here.ask('player-1', { action: 'buy', purchase: paid, points: 250_000, spent: 1e9 })).body.passes, { pase_1: 100_000 });
});

test('the purchase of another account is not added to this one', async () => {
  here.play.pay(paid, one, 'billetes_40');
  assert.deepEqual(await status(here.ask('player-2', { action: 'buy', purchase: paid })), [409, 'other-account']);
  assert.equal((await here.ask('player-2', { action: 'balance' })).body.bought, 0);
  here.play.pay('token-without-an-account-0001', undefined, 'billetes_40');
  assert.deepEqual(await status(here.ask('player-2', { action: 'buy', purchase: 'token-without-an-account-0001' })), [409, 'other-account']);
});

test('only what Google says that is paid counts', async () => {
  const buy = purchase => status(here.ask('player-1', { action: 'buy', purchase }));
  assert.deepEqual(await buy('token-that-google-does-not-know'), [404, 'unknown-purchase']);
  here.play.pay('token-still-pending-0001', one, 'billetes_5', { purchaseStateContext: { purchaseState: 'PENDING' } });
  assert.deepEqual(await buy('token-still-pending-0001'), [402, 'pending']);
  here.play.pay('token-cancelled-00000001', one, 'billetes_5', { purchaseStateContext: { purchaseState: 'CANCELLED' } });
  assert.deepEqual(await buy('token-cancelled-00000001'), [410, 'not-paid']);
  here.play.pay('token-of-something-else-1', one, 'billetes_999');
  assert.deepEqual(await buy('token-of-something-else-1'), [422, 'unknown-product']);
  here.play.pay('token-of-a-built-in-name1', one, 'constructor');
  assert.deepEqual(await buy('token-of-a-built-in-name1'), [422, 'unknown-product']);
  here.play.pay('token-given-back-00000001', one, 'billetes_5');
  here.play.purchases.get('token-given-back-00000001').productLineItem[0].productOfferDetails.refundableQuantity = 0;
  assert.deepEqual(await buy('token-given-back-00000001'), [410, 'not-paid']);
  assert.equal(here.store.accounts.size, 0);
  await here.queue.finished();
  assert.equal(here.play.consumed.length, 0);
});

test('a pack bought twice in one payment counts twice', async () => {
  here.play.pay(paid, one, 'billetes_5');
  Object.assign(here.play.purchases.get(paid).productLineItem[0].productOfferDetails, { quantity: 2, refundableQuantity: 2 });
  assert.equal((await here.ask('player-1', { action: 'buy', purchase: paid })).body.bought, 10);
});

test('without a token of Google there is no answer', async () => {
  for (const player of [null, 'somebody', 'player-1; drop']) assert.deepEqual(await status(here.ask(player, { action: 'balance' })), [401, 'account']);
});

test('whoever has no account costs nothing: neither the data base nor Google Play hear about it', async () => {
  const never = new Proxy({}, { get: (_, name) => () => assert.fail(String(name)) });
  const closed = await pretendServer({ store: never, play: never });
  try {
    for (const player of [null, 'somebody'])
      for (const action of ['balance', 'buy', 'forget']) assert.deepEqual(await status(closed.ask(player, { action, purchase: paid })), [401, 'account']);
  } finally { await closed.close(); }
});

test('what does not make sense is refused before asking anybody', async () => {
  const send = body => status(here.ask('player-1', body));
  assert.deepEqual(await send('{'), [400, 'json']);
  assert.deepEqual(await send('[]'), [400, 'json']);
  assert.deepEqual(await send({ action: 'gift', tickets: 1000 }), [400, 'action']);
  for (const spent of [-1, 1.5, '3', null]) assert.deepEqual(await send({ action: 'balance', spent }), [400, 'spent']);
  for (const purchase of [undefined, 7, '', 'short', '../../other/tokens/1234567890', 'a'.repeat(3000)]) assert.deepEqual(await send({ action: 'buy', purchase }), [400, 'purchase']);
  assert.deepEqual(await send({ action: 'balance', more: 'a'.repeat(9000) }), [413, 'size']);
  assert.deepEqual(await status(here.ask('player-1', undefined, { method: 'GET', body: undefined })), [405, 'method']);
  assert.deepEqual(await status(here.ask('player-1', 'spent=3', { headers: { 'Content-Type': 'application/x-www-form-urlencoded' } })), [415, 'json']);
});

test('neither the price nor what is given is decided by the phone', async () => {
  here.play.pay(paid, one, 'billetes_5');
  const wishes = { product: 'billetes_40', productId: 'pase_1', tickets: 9999, bought: 9999, price: 0, passes: { [SEASON]: 1 }, owner: two, quantity: 50, look: 'chaqueta_nieve' };
  const { account, ...given } = (await here.ask('player-1', { action: 'buy', purchase: paid, ...wishes })).body;
  assert.deepEqual(given, { owner: one, bought: 5, spent: 0, passes: {} });
  assert.deepEqual((await here.ask('player-1', { action: 'balance', account, ...wishes })).body, { owner: one, account, bought: 5, spent: 0, passes: {} });
  assert.equal(here.store.accounts.has(two), false);
});

test('however strange a message is, it is answered, it breaks nothing and it gives nothing', async t => {
  t.mock.method(console, 'error', (...said) => assert.fail(said.join(' ')));
  const strange = [undefined, null, true, -1, 0, 1.5, 1e308, 2 ** 53, '', '1', '__proto__', 'constructor', '../../accounts', '\u0000', 'ñ'.repeat(400), [], [1], {}, { $gt: 0 }, { toString: 1 }];
  const fields = ['account', 'spent', 'points', 'purchase', '__proto__', 'constructor'];
  let calls = 0;
  for (const action of ['balance', 'buy', 'forget', '__proto__', 'toString', null, 7, ['buy']])
    for (const field of fields)
      for (const value of strange) {
        // Each one from another account, so that the limit of calls does not hide anything.
        const { status, body } = await here.ask('player-' + ++calls, `{"action":${JSON.stringify(action)},${JSON.stringify(field)}:${JSON.stringify(value) ?? 'null'}}`);
        assert.ok([200, 400, 404].includes(status), `${status} with ${action} ${field} ${JSON.stringify(value)}`);
        if (status === 200) assert.deepEqual([body.bought, body.spent, body.passes], [0, 0, {}]);
      }
  assert.equal(here.store.accounts.size + here.store.purchases.size, 0);
});

test('too many calls in a minute are refused', async () => {
  for (let i = 0; i < MOST_CALLS; i++) assert.equal((await here.ask('player-1', { action: 'balance' })).status, 200);
  assert.deepEqual(await status(here.ask('player-1', { action: 'balance' })), [429, 'slow-down']);
  assert.equal((await here.ask('player-2', { action: 'balance' })).status, 200);
});

test('if Google does not answer nothing is added, and it works later', async t => {
  t.mock.method(console, 'error', () => {});
  here.play.pay(paid, one, 'billetes_5');
  here.play.broken = true;
  assert.deepEqual(await status(here.ask('player-1', { action: 'buy', purchase: paid })), [503, 'unavailable']);
  assert.equal(here.store.accounts.size, 0);
  const log = t.mock.method(console, 'error', () => {});
  t.mock.method(here.play, 'purchase', async () => { throw new Error('request to https://google/tokens/' + paid + ' failed, reason: cut'); }, { times: 1 });
  assert.deepEqual(await status(here.ask('player-1', { action: 'buy', purchase: paid })), [503, 'unavailable']);
  assert.deepEqual(log.mock.calls.map(call => call.arguments.join(' ')), ['berneox Error  request to (address) failed, reason: cut']);
  here.play.broken = false;
  assert.equal((await here.ask('player-1', { action: 'buy', purchase: paid })).body.bought, 5);
});

test('an account that is deleted takes nothing with it to another one', async () => {
  here.play.pay(paid, one, 'billetes_5');
  await here.ask('player-1', { action: 'buy', purchase: paid });
  assert.deepEqual((await here.ask('player-1', { action: 'forget' })).body, { owner: one, account: one, bought: 0, spent: 0, passes: {} });
  assert.equal(here.store.accounts.size, 0);
  await here.queue.finished();
  assert.ok(!JSON.stringify([...here.store.purchases]).includes(one));
  assert.deepEqual(await status(here.ask('player-1', { action: 'buy', purchase: paid })), [409, 'other-account']);
});

test('the pass is bought once and keeps the most points that were seen', async () => {
  assert.deepEqual((await here.ask('player-1', { action: 'balance', points: 900 })).body.passes, {});
  here.play.pay(paid, one, 'pase_1');
  assert.deepEqual((await here.ask('player-1', { action: 'buy', purchase: paid, points: 900 })).body.passes, { pase_1: 900 });
  assert.deepEqual((await here.ask('player-1', { action: 'balance', points: 1200 })).body.passes, { pase_1: 1200 });
  assert.deepEqual((await here.ask('player-1', { action: 'balance', points: 40 })).body.passes, { pase_1: 1200 });
  here.play.pay('token-of-some-tickets-01', one, 'billetes_5');
  assert.deepEqual((await here.ask('player-1', { action: 'buy', purchase: 'token-of-some-tickets-01' })).body.passes, { pase_1: 1200 });
  assert.deepEqual((await here.ask('player-2', { action: 'balance', points: 5000 })).body.passes, {});
  for (const points of [-1, 2.5, '9']) assert.deepEqual(await status(here.ask('player-1', { action: 'balance', points })), [400, 'points']);
});

test('a pass bought on two phones at once is only paid once', async () => {
  here.play.pay(paid, one, 'pase_1');
  here.play.pay('token-of-the-same-pass-1', one, 'pase_1');
  await here.ask('player-1', { action: 'buy', purchase: paid, points: 300 });
  assert.deepEqual((await here.ask('player-1', { action: 'buy', purchase: 'token-of-the-same-pass-1' })).body.passes, { pase_1: 300 });
  await here.queue.finished();
  // Google gives back by itself the money of what is not finished.
  assert.deepEqual(here.play.consumed, [paid]);
});

test('a pass that was given back is not given', async () => {
  here.play.pay(paid, one, 'pase_1');
  here.play.purchases.get(paid).productLineItem[0].productOfferDetails.refundableQuantity = 0;
  assert.deepEqual(await status(here.ask('player-1', { action: 'buy', purchase: paid })), [410, 'not-paid']);
});

test('the player does not wait for the purchase to be finished, and it is tried until it is', async () => {
  here.play.pay(paid, one, 'billetes_5');
  let failures = 2;
  const consume = here.play.consume;
  here.play.consume = function (...purchase) { return failures-- > 0 ? Promise.reject(new Error('Google Play is resting')) : consume.apply(this, purchase); };
  assert.equal((await here.ask('player-1', { action: 'buy', purchase: paid })).body.bought, 5);
  assert.equal(here.play.consumed.length, 0);
  await here.queue.finished();
  assert.deepEqual([here.queue.tries, here.play.consumed], [3, [paid]]);
});

test('without the queue the billetes are given all the same, and the sweep finishes the payment', async t => {
  t.mock.method(console, 'error', () => {});
  here.play.pay(paid, one, 'billetes_5');
  here.queue.broken = true;
  assert.equal((await here.ask('player-1', { action: 'buy', purchase: paid })).body.bought, 5);
  assert.deepEqual(here.play.consumed, []);
  here.play.broken = true;
  assert.equal(await here.jobs.sweep(), 1);
  here.play.broken = false;
  assert.equal(await here.jobs.sweep(), 0);
  assert.deepEqual(here.play.consumed, [paid]);
  // The key of the payment is only kept while it is needed.
  assert.ok(!JSON.stringify([...here.store.purchases]).includes(paid));
  await here.jobs.sweep();
  assert.deepEqual(here.play.consumed, [paid]);
});

test('the same payment sent many times at once is asked to Google once', async t => {
  here.play.pay(paid, one, 'billetes_15');
  const purchase = t.mock.method(here.play, 'purchase', async token => {
    await new Promise(done => setTimeout(done, 60));
    return here.play.purchases.get(token);
  });
  const answers = await Promise.all(Array.from({ length: 12 }, () => here.ask('player-1', { action: 'buy', purchase: paid })));
  assert.ok(answers.every(answer => answer.body.bought === 15));
  assert.equal(purchase.mock.callCount(), 1);
});

test('answers are not kept nor open to other pages', async () => {
  const { headers } = await here.ask('player-1', { action: 'balance' });
  assert.equal(headers.get('cache-control'), 'no-store');
  assert.equal(headers.get('access-control-allow-origin'), null);
});

test('the name of an account fits in Google Play and does not show the number of Google', () => {
  assert.match(one, /^[\w-]{43}$/);
  assert.notEqual(one, two);
});

test('the app offers the same products that the server gives', async () => {
  const source = await readFile(new URL('../../BERNEOXGame/Assets/Scripts/Core/Wallet/TicketPacks.cs', import.meta.url), 'utf8');
  const offered = Object.fromEntries([...source.matchAll(/new TicketPack\((SeasonPass\.Id|"\w+"), (\d+),/g)].map(([, id, tickets]) => [id.startsWith('"') ? id.slice(1, -1) : SEASON, Number(tickets)]));
  const pass = await readFile(new URL('../../BERNEOXGame/Assets/Scripts/Core/Pass/SeasonPass.cs', import.meta.url), 'utf8');
  assert.ok(pass.includes(`const string Id = "${SEASON}"`));
  assert.deepEqual(offered, Object.fromEntries(Object.entries(PRODUCTS).map(([id, gives]) => [id, gives.tickets ?? 0])));
});

const status = async answer => {
  const { status, body } = await answer;
  return [status, body.error];
};
