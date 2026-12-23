// The accounts in the emulator of Firestore. It runs only while that is on: see README.md.
import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { createTickets, ownerOf } from '../src/tickets.js';
import { createStore } from '../src/store.js';
import { pretendIdentity, pretendPlay } from './pretend.js';

const skip = process.env.FIRESTORE_EMULATOR_HOST ? false : 'the emulator of Firestore is not on';
const run = Date.now().toString(36);
const [one, two] = ['player-1', 'player-2'].map(player => ownerOf('number-of-' + player));
let db, app, now = Date.now();
const play = pretendPlay();
let ask;

before(async () => {
  if (skip) return;
  const { initializeApp } = await import('firebase-admin/app');
  const { getFirestore } = await import('firebase-admin/firestore');
  app = initializeApp({ projectId: 'demo-berneox-' + run });
  db = getFirestore(app);
  const tickets = createTickets({ identity: pretendIdentity, play, store: createStore(db, () => now) });
  ask = (player, body) => tickets({ idToken: player, body });
});
after(async () => {
  if (skip) return;
  const { deleteApp } = await import('firebase-admin/app');
  await deleteApp(app);
});

test('the same payment sent many times at once is added once', { skip }, async () => {
  play.pay('token-sent-many-times-01', one, 'billetes_15');
  const send = () => ask('player-1', { action: 'buy', purchase: 'token-sent-many-times-01', spent: 0 });
  // The data base may turn away some of those that collide. The phone then sends the payment again later.
  const answers = await Promise.allSettled(Array.from({ length: 6 }, send));
  for (const answer of answers) if (answer.status === 'fulfilled') assert.deepEqual(answer.value, { owner: one, bought: 15, spent: 0 });
  assert.deepEqual(await send(), { owner: one, bought: 15, spent: 0 });
  assert.equal((await db.collection('purchases').get()).size, 1);
});

test('two different payments at once are both added', { skip }, async () => {
  now += 120_000;
  for (const token of ['token-of-two-at-once-001', 'token-of-two-at-once-002']) play.pay(token, two, 'billetes_5');
  const send = purchase => ask('player-2', { action: 'buy', purchase });
  const tokens = ['token-of-two-at-once-001', 'token-of-two-at-once-002'];
  const answers = await Promise.allSettled(tokens.map(send));
  for (const [i, answer] of answers.entries()) if (answer.status === 'rejected') await send(tokens[i]);
  assert.deepEqual(await ask('player-2', { action: 'balance', spent: 3 }), { owner: two, bought: 10, spent: 3 });
  assert.deepEqual(await ask('player-2', { action: 'balance', spent: 0 }), { owner: two, bought: 10, spent: 3 });
});

test('nothing in the data base says who the player is', { skip }, async () => {
  const saved = JSON.stringify([...(await db.collection('accounts').get()).docs, ...(await db.collection('purchases').get()).docs].map(each => [each.id, each.data()]));
  assert.ok(!saved.includes('number-of-player') && !saved.includes('token-of') && !saved.includes('token-sent'));
});

test('calls are counted for each minute', { skip }, async () => {
  now += 120_000;
  for (let i = 0; i < 30; i++) await ask('player-1', { action: 'balance' });
  await assert.rejects(ask('player-1', { action: 'balance' }), { status: 429 });
  now += 60_000;
  assert.equal((await ask('player-1', { action: 'balance' })).bought, 15);
});

test('a deleted account leaves the payments without an owner', { skip }, async () => {
  now += 120_000;
  await ask('player-1', { action: 'forget' });
  assert.equal((await db.collection('accounts').doc(one).get()).exists, false);
  const left = await db.collection('purchases').where('product', '==', 'billetes_15').get();
  assert.deepEqual(left.docs.map(each => each.data().owner), [null]);
  await assert.rejects(ask('player-1', { action: 'buy', purchase: 'token-sent-many-times-01' }), { status: 409 });
});
