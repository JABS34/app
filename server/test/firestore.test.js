// The accounts in the emulator of Firestore. It runs only while that is on: see README.md.
import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { createJobs } from '../src/jobs.js';
import { createTickets, ownerOf } from '../src/tickets.js';
import { pretendIdentity, pretendPlay, pretendQueue } from './pretend.js';

const skip = process.env.FIRESTORE_EMULATOR_HOST ? false : 'the emulator of Firestore is not on';
const run = Date.now().toString(36);
const [one, two] = ['player-1', 'player-2'].map(player => ownerOf('number-of-' + player));
let db, app, now = Date.now();
const play = pretendPlay();
let ask, store, queue, instance;

before(async () => {
  if (skip) return;
  const { initializeApp } = await import('firebase-admin/app');
  const { getFirestore } = await import('firebase-admin/firestore');
  const { createStore } = await import('../src/store.js');
  app = initializeApp({ projectId: 'demo-berneox-' + run });
  db = getFirestore(app);
  // Pages of two, so that a few payments already need more than one.
  store = createStore(db, () => now, 2);
  queue = pretendQueue(createJobs({ play, store }));
  instance = () => createTickets({ identity: pretendIdentity, play, store, queue, allow: () => true, now: () => now });
  const tickets = instance();
  ask = (player, body) => tickets({ idToken: player, body });
});
after(async () => {
  if (skip) return;
  const { deleteApp } = await import('firebase-admin/app');
  await deleteApp(app);
});

test('the same payment sent many times at once is added once', { skip }, async () => {
  play.pay('token-sent-many-times-01', one, 'billetes_15');
  const send = many => many({ idToken: 'player-1', body: { action: 'buy', purchase: 'token-sent-many-times-01', spent: 0 } });
  // Each one through its own instance of the server: only the data base can see that they are the same.
  for (const answer of await Promise.all(Array.from({ length: 8 }, () => send(instance())))) assert.deepEqual(answer, { owner: one, bought: 15, spent: 0, passes: {} });
  assert.deepEqual(await send(instance()), { owner: one, bought: 15, spent: 0, passes: {} });
  assert.equal((await db.collection('purchases').get()).size, 1);
});

test('two different payments at once are both added', { skip }, async () => {
  now += 120_000;
  for (const token of ['token-of-two-at-once-001', 'token-of-two-at-once-002']) play.pay(token, two, 'billetes_5');
  const send = purchase => ask('player-2', { action: 'buy', purchase });
  const tokens = ['token-of-two-at-once-001', 'token-of-two-at-once-002'];
  await Promise.all(tokens.map(send));
  assert.deepEqual(await ask('player-2', { action: 'balance', spent: 3 }), { owner: two, bought: 10, spent: 3, passes: {} });
  assert.deepEqual(await ask('player-2', { action: 'balance', spent: 0 }), { owner: two, bought: 10, spent: 3, passes: {} });
});

test('nothing in the data base says who the player is', { skip }, async () => {
  const saved = JSON.stringify([...(await db.collection('accounts').get()).docs, ...(await db.collection('purchases').get()).docs].map(each => [each.id, each.data()]));
  assert.ok(!saved.includes('number-of-player') && !saved.includes('token-of') && !saved.includes('token-sent'));
});

test('the pass is kept with its points', { skip }, async () => {
  play.pay('token-of-the-pass-000001', two, 'pase_1');
  assert.deepEqual((await ask('player-2', { action: 'buy', purchase: 'token-of-the-pass-000001', points: 300 })).passes, { pase_1: 300 });
  assert.deepEqual(await ask('player-2', { action: 'balance', points: 750 }), { owner: two, bought: 10, spent: 3, passes: { pase_1: 750 } });
  assert.deepEqual((await ask('player-2', { action: 'balance', points: 20 })).passes, { pase_1: 750 });
  // Something else bought afterwards does not take it away, and buying it again does not start it over.
  play.pay('token-after-the-pass-001', two, 'billetes_5');
  assert.deepEqual(await ask('player-2', { action: 'buy', purchase: 'token-after-the-pass-001' }), { owner: two, bought: 15, spent: 3, passes: { pase_1: 750 } });
  play.pay('token-of-the-pass-again1', two, 'pase_1');
  assert.deepEqual((await ask('player-2', { action: 'buy', purchase: 'token-of-the-pass-again1' })).passes, { pase_1: 750 });
});

test('an answer that comes late does not bring back what is larger, nor an account that was deleted', { skip }, async () => {
  const three = ownerOf('number-of-player-3');
  play.pay('token-of-the-third-00001', three, 'billetes_40');
  await ask('player-3', { action: 'buy', purchase: 'token-of-the-third-00001' });
  await Promise.all([9, 4, 12, 1, 7].map(spent => ask('player-3', { action: 'balance', spent })));
  assert.equal((await ask('player-3', { action: 'balance' })).spent, 12);
  await Promise.all([ask('player-3', { action: 'forget' }), ...[20, 21, 22].map(spent => ask('player-3', { action: 'balance', spent }))]);
  assert.equal((await db.collection('accounts').doc(three).get()).exists, false);
});

test('a deleted account leaves the payments without an owner', { skip }, async () => {
  now += 120_000;
  for (let i = 0; i < 6; i++) {
    play.pay('token-of-many-more-0000' + i, one, 'billetes_5');
    await ask('player-1', { action: 'buy', purchase: 'token-of-many-more-0000' + i });
  }
  now += 1000;
  await ask('player-1', { action: 'forget' });
  // Somebody who comes back at once and buys again, before the queue has got there.
  now += 1000;
  play.pay('token-after-coming-back-1', one, 'billetes_40');
  assert.equal((await ask('player-1', { action: 'buy', purchase: 'token-after-coming-back-1' })).bought, 40);
  await queue.finished();
  assert.equal((await db.collection('purchases').where('owner', '==', one).get()).size, 1);
  // The seven of this one, and the one of the account that was deleted before.
  assert.equal((await db.collection('purchases').where('owner', '==', null).get()).size, 8);
  await ask('player-1', { action: 'forget' });
  await queue.finished();
  assert.equal((await db.collection('accounts').doc(one).get()).exists, false);
  assert.equal((await db.collection('purchases').where('owner', '==', one).get()).size, 0);
  await assert.rejects(ask('player-1', { action: 'buy', purchase: 'token-sent-many-times-01' }), { status: 409 });
});
