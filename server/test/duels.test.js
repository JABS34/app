import assert from 'node:assert/strict';
import { after, before, beforeEach, test } from 'node:test';
import { LETTERS, LIFE, createDuels } from '../src/duels.js';
import { pretendDuels, pretendRooms } from './pretend.js';

const [host, guest, third] = ['a', 'b', 'c'].map(letter => letter.repeat(32));
const game = { game: 3, variant: 1, seed: 40000, edition: 7 }, editions = [1, 2, 3, 7, 5];
let now, server, ask, rooms;

before(async () => {
  now = 1_800_000_000_000;
  server = await pretendDuels({ now: () => now });
  ({ ask, rooms } = server);
});
after(() => server.close());
// Each test in its own minute, so that none spends the calls of another.
beforeEach(() => { now += 3_600_000; });

const open = async (more = {}) => (await ask({ action: 'open', key: host, ...game, ...more })).body.room;
const join = (room, key = guest, more = {}) => ask({ action: 'join', room, key, editions, ...more });
const tell = (room, key, more = {}) => ask({ action: 'tell', room, key, step: 0, mark: 0, ...more });

test('two people with the same code get the same game and start at the same time', async () => {
  const room = await open();
  assert.match(room, new RegExp(`^[${LETTERS}]{6}$`));
  assert.equal((await tell(room, host)).body.joined, false);
  const came = await join(room);
  assert.equal(came.status, 200);
  assert.deepEqual([came.body.game, came.body.variant, came.body.seed, came.body.edition], [3, 1, 40000, 7]);
  assert.equal((await tell(room, host, { ready: true })).body.startsIn, -1);
  assert.equal((await tell(room, guest, { ready: true })).body.startsIn, 4000);
  now += 1500;
  assert.equal((await tell(room, host, { ready: true })).body.startsIn, 2500);
});

test('each one sees how far the other is, and what has ended does not change', async () => {
  const room = await open();
  await join(room);
  await tell(room, guest, { step: 4, mark: 560 });
  const seen = (await tell(room, host, { step: 5, mark: 700 })).body;
  assert.deepEqual([seen.step, seen.mark, seen.done, seen.gone], [4, 560, false, false]);
  await tell(room, guest, { step: 10, mark: 1240, done: true });
  await tell(room, guest, { step: 10, mark: 9999 });
  now += 60_000;
  const end = (await tell(room, host, { step: 10, mark: 980, done: true })).body;
  assert.deepEqual([end.mark, end.done, end.gone], [1240, true, false]);
  assert.ok(!JSON.stringify(end).includes(guest), 'the key of the other player is told');
});

test('a lost answer can be asked again, and nobody else fits', async () => {
  const room = await open();
  assert.equal((await join(room)).status, 200);
  assert.equal((await join(room)).status, 200);
  const late = await join(room, third);
  assert.deepEqual([late.status, late.body.error], [409, 'full']);
  assert.equal((await tell(room, third)).status, 404);
  assert.equal(rooms.rooms.get(room).players.length, 2);
});

test('whoever has other questions is told before sitting down, and the seat stays free', async () => {
  const room = await open();
  const other = await join(room, guest, { editions: [1, 2, 3, 8, 5] });
  assert.deepEqual([other.status, other.body.error], [409, 'version']);
  assert.equal((await join(room, third)).status, 200);
});

test('silence and leaving are told, and coming back too', async () => {
  const room = await open();
  await join(room);
  now += 31_000;
  assert.equal((await tell(room, host)).body.gone, true);
  // The other one comes back out of a tunnel: the host is there, and now both know it.
  assert.equal((await tell(room, guest)).body.gone, false);
  assert.equal((await tell(room, host)).body.gone, false);
  await ask({ action: 'leave', room, key: guest });
  assert.equal((await tell(room, host)).body.gone, true);
  const left = await open();
  await ask({ action: 'leave', room: left, key: host });
  assert.equal((await join(left)).status, 404);
});

test('a room that nobody uses stops existing', async () => {
  const room = await open();
  now += LIFE;
  assert.equal((await tell(room, host)).status, 404);
  const empty = await open();
  now += 31_000;
  assert.equal((await join(empty)).status, 404);
});

test('nothing is written while there is nothing new', async () => {
  const room = await open();
  await join(room);
  await tell(room, host, { step: 1, mark: 100 });
  const before = rooms.writes;
  for (let i = 0; i < 4; i++) { now += 2000; await tell(room, host, { step: 1, mark: 100 }); }
  assert.equal(rooms.writes, before);
  now += 2500;
  await tell(room, host, { step: 1, mark: 100 });
  assert.equal(rooms.writes, before + 1);
});

test('what makes no sense is refused', async () => {
  for (const wrong of [{ game: 5 }, { game: '3' }, { variant: 256 }, { seed: -1 }, { seed: 1.5 }, { edition: 16 }, { edition: undefined }, { key: 'x' }, { key: { $gt: '' } }])
    assert.equal((await ask({ action: 'open', key: host, ...game, ...wrong })).status, 400, JSON.stringify(wrong));
  const room = await open();
  for (const wrong of [{ mark: 131_072 }, { mark: null }, { step: -1 }, { step: '4' }]) assert.equal((await tell(room, host, wrong)).status, 400, JSON.stringify(wrong));
  for (const wrong of ['', 'AAAAAA', 'bcdfgh', room + 'B', '../../x', ['BCDFGH'], { a: 1 }, null]) assert.equal((await tell(wrong, host)).status, 404, JSON.stringify(wrong));
  for (const action of ['constructor', '__proto__', 'toString', '', null, 4]) assert.equal((await ask({ action, room, key: host })).status, 400, String(action));
  assert.equal((await fetch(server.address)).status, 405);
});

test('whoever tries codes is stopped, and cannot pass for somebody else', async () => {
  const room = await open();
  let stopped = 0;
  for (let i = 0; i < 40; i++) stopped += (await ask({ action: 'join', room: 'BCDFGH', key: guest, editions }, { 'X-Forwarded-For': `10.0.0.${i}, 203.0.113.9` })).status === 429;
  assert.equal(stopped, 16);
  assert.equal((await ask({ action: 'join', room, key: guest, editions }, { 'X-Forwarded-For': '203.0.113.10' })).status, 200);
});

test('a code that is taken is drawn again', async () => {
  const drawn = ['BCDFGH', 'BCDFGH', 'BCDFGJ'], mine = pretendRooms();
  const duels = createDuels({ rooms: mine, allow: () => true, now: () => now, draw: () => drawn.shift() });
  await duels({ body: { action: 'open', key: host, ...game } });
  assert.equal((await duels({ body: { action: 'open', key: guest, ...game } })).room, 'BCDFGJ');
});
