// The accounts in the emulator of Firestore. It runs only while that is on: see README.md.
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { after, before, test } from 'node:test';
import { createJobs } from '../src/jobs.js';
import { createTickets, ownerOf } from '../src/tickets.js';
import { pretendIdentity, pretendPlay, pretendQueue } from './pretend.js';

const skip = process.env.FIRESTORE_EMULATOR_HOST ? false : 'the emulator of Firestore is not on';
const run = Date.now().toString(36);
const [one, two] = ['player-1', 'player-2'].map(player => ownerOf('number-of-' + player));
let db, app, createStore, now = Date.now();
const play = pretendPlay();
let ask, store, jobs, queue, instance;
/** What an account has, without the id that it gets by chance. */
const what = ({ account, ...rest }) => rest;

before(async () => {
  if (skip) return;
  const { initializeApp } = await import('firebase-admin/app');
  const { getFirestore } = await import('firebase-admin/firestore');
  ({ createStore } = await import('../src/store.js'));
  app = initializeApp({ projectId: 'demo-berneox-' + run });
  db = getFirestore(app);
  // Pages of two, so that a few payments already need more than one.
  store = createStore(db, () => now, 2);
  jobs = createJobs({ play, store, now: () => now });
  queue = pretendQueue(jobs);
  instance = () => createTickets({ identity: pretendIdentity, play, store, queue, allow: () => true });
  const tickets = instance();
  ask = (player, body) => tickets({ idToken: player, body });
});
after(async () => {
  if (skip) return;
  const { deleteApp } = await import('firebase-admin/app');
  await deleteApp(app);
});

test('nobody but the server can read or write the data base, not even whoever has signed in and asks for their own account', { skip }, async () => {
  const root = 'http://' + process.env.FIRESTORE_EMULATOR_HOST, project = 'demo-rules-' + run, documents = `/v1/projects/${project}/databases/(default)/documents/`;
  const send = async (method, path, token, body) =>
    (await fetch(root + path, { method, headers: token ? { Authorization: 'Bearer ' + token } : {}, body: body && JSON.stringify(body) })).status;
  const content = await readFile(new URL('../firestore.rules', import.meta.url), 'utf8');
  assert.equal(await send('PUT', `/emulator/v1/projects/${project}:securityRules`, null, { rules: { files: [{ name: 'firestore.rules', content }] } }), 200);
  const part = data => Buffer.from(JSON.stringify(data)).toString('base64url'), seconds = Math.floor(Date.now() / 1000);
  const signedIn = [part({ alg: 'none', typ: 'JWT' }), part({
    iss: 'https://securetoken.google.com/' + project, aud: project, sub: one, user_id: one, iat: seconds, auth_time: seconds, exp: seconds + 3600, firebase: { sign_in_provider: 'google.com', identities: {} }
  }), ''].join('.');
  const mine = { fields: { bought: { integerValue: '9' } } };
  // This is how the server enters: without going through the rules.
  assert.equal(await send('PATCH', documents + 'accounts/' + one, 'owner', mine), 200);
  for (const token of [null, signedIn]) {
    for (const path of ['accounts/' + one, 'accounts', 'purchases', 'rooms', 'rooms/BCDFGH']) assert.equal(await send('GET', documents + path, token), 403, path);
    assert.equal(await send('PATCH', documents + 'accounts/' + one, token, mine), 403);
    assert.equal(await send('DELETE', documents + 'accounts/' + one, token), 403);
  }
});

test('the same payment sent many times at once is added once', { skip }, async () => {
  play.pay('token-sent-many-times-01', one, 'billetes_15');
  const send = many => many({ idToken: 'player-1', body: { action: 'buy', purchase: 'token-sent-many-times-01', spent: 0 } });
  // Each one through its own instance of the server: only the data base can see that they are the same.
  for (const answer of await Promise.all(Array.from({ length: 8 }, () => send(instance())))) assert.deepEqual(what(answer), { owner: one, bought: 15, spent: 0, passes: {} });
  assert.deepEqual(what(await send(instance())), { owner: one, bought: 15, spent: 0, passes: {} });
  assert.equal((await db.collection('purchases').get()).size, 1);
});

test('two different payments at once are both added', { skip }, async () => {
  now += 120_000;
  for (const token of ['token-of-two-at-once-001', 'token-of-two-at-once-002']) play.pay(token, two, 'billetes_5');
  const send = purchase => ask('player-2', { action: 'buy', purchase });
  const tokens = ['token-of-two-at-once-001', 'token-of-two-at-once-002'];
  await Promise.all(tokens.map(send));
  const { account } = await ask('player-2', { action: 'balance' });
  assert.deepEqual(await ask('player-2', { action: 'balance', account, spent: 3 }), { owner: two, account, bought: 10, spent: 3, passes: {} });
  assert.deepEqual(await ask('player-2', { action: 'balance', account, spent: 0 }), { owner: two, account, bought: 10, spent: 3, passes: {} });
  assert.equal((await ask('player-2', { action: 'balance', account: 'of-another-one', spent: 9 })).spent, 3);
});

test('nothing in the data base says who the player is', { skip }, async () => {
  await queue.finished();
  const saved = JSON.stringify([...(await db.collection('accounts').get()).docs, ...(await db.collection('purchases').get()).docs].map(each => [each.id, each.data()]));
  assert.ok(!saved.includes('number-of-player') && !saved.includes('token-of') && !saved.includes('token-sent'));
});

test('the pass is kept with its points', { skip }, async () => {
  play.pay('token-of-the-pass-000001', two, 'pase_1');
  assert.deepEqual((await ask('player-2', { action: 'buy', purchase: 'token-of-the-pass-000001', points: 300 })).passes, { pase_1: 300 });
  assert.deepEqual(what(await ask('player-2', { action: 'balance', points: 750 })), { owner: two, bought: 10, spent: 3, passes: { pase_1: 750 } });
  assert.deepEqual((await ask('player-2', { action: 'balance', points: 20 })).passes, { pase_1: 750 });
  // Something else bought afterwards does not take it away, and buying it again does not start it over.
  play.pay('token-after-the-pass-001', two, 'billetes_5');
  assert.deepEqual(what(await ask('player-2', { action: 'buy', purchase: 'token-after-the-pass-001' })), { owner: two, bought: 15, spent: 3, passes: { pase_1: 750 } });
  play.pay('token-of-the-pass-again1', two, 'pase_1');
  assert.deepEqual((await ask('player-2', { action: 'buy', purchase: 'token-of-the-pass-again1' })).passes, { pase_1: 750 });
  await queue.finished();
  assert.ok(play.consumed.includes('token-of-the-pass-000001') && !play.consumed.includes('token-of-the-pass-again1'));
});

test('an answer that comes late does not bring back what is larger, nor an account that was deleted', { skip }, async () => {
  const three = ownerOf('number-of-player-3');
  play.pay('token-of-the-third-00001', three, 'billetes_40');
  const { account } = await ask('player-3', { action: 'buy', purchase: 'token-of-the-third-00001' });
  await Promise.all([9, 4, 12, 1, 7].map(spent => ask('player-3', { action: 'balance', account, spent })));
  assert.equal((await ask('player-3', { action: 'balance' })).spent, 12);
  await Promise.all([ask('player-3', { action: 'forget' }), ...[20, 21, 22].map(spent => ask('player-3', { action: 'balance', account, spent }))]);
  assert.equal((await db.collection('accounts').doc(three).get()).exists, false);
});

test('once an account is deleted nothing says whose its payments were', { skip }, async () => {
  const { account } = await ask('player-1', { action: 'balance' });
  await ask('player-1', { action: 'forget' });
  assert.equal((await db.collection('accounts').doc(one).get()).exists, false);
  // Somebody who comes back at once and buys again. What a phone remembers of the other account does not count.
  play.pay('token-after-coming-back-1', one, 'billetes_40');
  const back = await ask('player-1', { action: 'buy', purchase: 'token-after-coming-back-1', account, spent: 12 });
  assert.deepEqual([back.bought, back.spent], [40, 0]);
  await Promise.all([
    assert.rejects(ask('player-1', { action: 'buy', purchase: 'token-sent-many-times-01' }), { status: 409 }),
    assert.doesNotReject(ask('player-1', { action: 'buy', purchase: 'token-after-coming-back-1' }))
  ]);
  const all = JSON.stringify((await db.collection('purchases').get()).docs.map(each => each.data()));
  assert.ok(![one, two].some(owner => all.includes(owner)));
});

test('a payment that is being written while its account is deleted is not lost', { skip }, async () => {
  const four = ownerOf('number-of-player-4');
  play.pay('token-of-the-fourth-0001', four, 'billetes_5');
  await ask('player-4', { action: 'buy', purchase: 'token-of-the-fourth-0001' });
  play.pay('token-of-the-fourth-0002', four, 'billetes_15');
  // Deleted between the moment when the server looks at the account and the one when it writes.
  let isLate = true;
  const slow = createStore(new Proxy(db, { get: (target, name) => name !== 'getAll' ? typeof target[name] === 'function' ? target[name].bind(target) : target[name] : async (...documents) => {
    const found = await target.getAll(...documents);
    if (isLate) await store.forget(four);
    isLate = false;
    return found;
  } }), () => now, 2);
  const tickets = createTickets({ identity: pretendIdentity, play, store: slow, queue, allow: () => true });
  assert.equal((await tickets({ idToken: 'player-4', body: { action: 'buy', purchase: 'token-of-the-fourth-0002' } })).bought, 15);
  assert.equal((await ask('player-4', { action: 'buy', purchase: 'token-of-the-fourth-0002' })).bought, 15);
});

test('what the queue never heard about is finished later', { skip }, async t => {
  t.mock.method(console, 'error', () => {});
  await queue.finished();
  queue.broken = true;
  const tokens = [1, 2, 3, 4, 5].map(i => 'token-that-nobody-heard-' + i);
  for (const token of tokens) {
    play.pay(token, two, 'billetes_5');
    await ask('player-2', { action: 'buy', purchase: token });
  }
  queue.broken = false;
  // The queue still has time for its own tries.
  assert.equal(await jobs.sweep(), 0);
  assert.ok(!tokens.some(token => play.consumed.includes(token)));
  now += 3 * 3_600_000;
  assert.equal(await jobs.sweep(), 0);
  assert.ok(tokens.every(token => play.consumed.includes(token)));
  const left = await db.collection('purchases').where('unfinished', '==', true).get();
  assert.equal(left.size, 0);
  assert.ok(!JSON.stringify((await db.collection('purchases').get()).docs.map(each => each.data())).includes('token-that'));
});

test('two that sit down at once in the same room: one of them is told that it is full', { skip }, async () => {
  const { createDuels } = await import('../src/duels.js'), { createRooms } = await import('../src/rooms.js');
  let time = Date.now();
  const rooms = createRooms(db), duels = createDuels({ rooms, allow: () => true, now: () => time });
  const say = (action, key, more) => duels({ body: { action, key: key.repeat(32), step: 0, mark: 0, editions: [0, 0, 0, 0, 0], ...more } });
  const { room } = await say('open', 'a', { game: 1, variant: 9, seed: 5, edition: 0 });
  const ends = await Promise.allSettled(['b', 'c', 'd', 'e'].map(key => say('join', key, { room })));
  assert.deepEqual(ends.map(end => end.status === 'fulfilled' ? 'in' : end.reason.code).sort(), ['full', 'full', 'full', 'in']);
  const other = 'bcde'[ends.findIndex(end => end.status === 'fulfilled')];
  // Both speak at the same time, over and over, and nothing of what they say is lost.
  for (let i = 1; i <= 5; i++) await Promise.all([say('tell', 'a', { room, ready: true, step: i, mark: i * 10 }), say('tell', other, { room, ready: true, step: i, mark: i * 7 })]);
  const seen = await say('tell', 'a', { room, step: 5, mark: 50 });
  assert.deepEqual([seen.step, seen.mark, seen.startsIn], [5, 35, 4000]);
  assert.equal(typeof (await db.collection('rooms').doc(room).get()).data().expires.toMillis(), 'number');
  time += 30 * 60_000;
  await assert.rejects(say('tell', 'a', { room }), { code: 'room' });
});
