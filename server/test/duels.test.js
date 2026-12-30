import assert from 'node:assert/strict';
import { after, before, beforeEach, test } from 'node:test';
import { openRooms } from './rooms.js';

const [host, guest, third] = ['a', 'b', 'c'].map(letter => letter.repeat(32));
const race = { game: 3, variant: 0, seed: 40000, edition: 7 }, chess = { ...race, variant: 1 }, editions = [1, 2, 3, 7];
const SECOND = 1000, MINUTE = 60 * SECOND;
let now, rooms;

before(async () => {
  now = 1_800_000_000_000;
  rooms = await openRooms({ now: () => now });
});
after(() => rooms.close());
// Each test in its own hour, so that none spends the calls of another.
beforeEach(() => { now += 60 * MINUTE; });

const ask = (body, headers) => rooms.call(typeof body === 'string' ? body : JSON.stringify(body), headers);
const open = async (more = {}) => (await ask({ action: 'open', key: host, ...race, ...more })).body.room;
const join = (room, key = guest, more = {}) => ask({ action: 'join', room, key, editions, ...more });
const tell = (room, key, more = {}) => ask({ action: 'tell', room, key, step: 0, mark: 0, ready: true, ...more });
const say = async (room, key, heard, word) => (await tell(room, key, { heard, say: word })).body;
/** A game of chess with both sitting at the board. */
const table = async () => {
  const room = await open(chess);
  await join(room);
  await tell(room, host);
  await tell(room, guest);
  return room;
};

test('two people with the same code get the same game and start at the same time', async () => {
  const opened = await ask({ action: 'open', key: host, ...race });
  assert.equal(opened.status, 200);
  const { room } = opened.body;
  assert.match(room, /^[2-9BCDFGHJKMNPQRSTVWXYZ]{6}$/);
  assert.equal((await tell(room, host, { ready: false })).body.joined, false);
  const came = await join(room);
  assert.equal(came.status, 200);
  assert.deepEqual([came.body.game, came.body.variant, came.body.seed, came.body.edition], [3, 0, 40000, 7]);
  assert.equal((await tell(room, host)).body.startsIn, -1);
  assert.equal((await tell(room, guest)).body.startsIn, 4000);
  now += 1500;
  assert.equal((await tell(room, host)).body.startsIn, 2500);
});

test('each one sees how far the other is, and what has ended does not change', async () => {
  const room = await open();
  await join(room);
  await tell(room, guest, { step: 4, mark: 560 });
  const seen = (await tell(room, host, { step: 5, mark: 700 })).body;
  assert.deepEqual([seen.step, seen.mark, seen.done, seen.gone, seen.left], [4, 560, false, false, false]);
  await tell(room, guest, { step: 10, mark: 1240, done: true });
  await tell(room, guest, { step: 10, mark: 9999 });
  now += MINUTE;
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
  assert.equal((await rooms.look('select * from berneox.seats where code = $1', [room])).length, 2);
});

test('whoever has another version is told before sitting down, and the seat stays free', async () => {
  const room = await open();
  for (const other of [[1, 2, 3, 8], [], null, '1237', { 3: 7 }]) {
    const answer = await join(room, guest, { editions: other });
    assert.deepEqual([answer.status, answer.body.error], [409, 'version'], JSON.stringify(other));
  }
  assert.equal((await join(room, third)).status, 200);
});

test('silence and leaving are told apart, and coming back too', async () => {
  const room = await open();
  await join(room);
  now += 31 * SECOND;
  let heard = (await tell(room, host)).body;
  assert.deepEqual([heard.gone, heard.left], [true, false]);
  // The other one comes back out of a tunnel: the host is there, and now both know it.
  assert.equal((await tell(room, guest)).body.gone, false);
  assert.equal((await tell(room, host)).body.gone, false);
  await ask({ action: 'leave', room, key: guest });
  heard = (await tell(room, host)).body;
  assert.deepEqual([heard.gone, heard.left], [true, true]);
  await ask({ action: 'leave', room, key: host });
  assert.equal((await rooms.look('select * from berneox.rooms where code = $1', [room])).length, 0, 'an empty room stays');
  const left = await open();
  await ask({ action: 'leave', room: left, key: host });
  assert.equal((await join(left)).status, 404);
});

test('whoever is away sending the code is waited for', async () => {
  const room = await open();
  now += 9 * MINUTE;
  const came = await join(room);
  assert.deepEqual([came.status, came.body.gone, came.body.left], [200, true, false]);
  assert.equal((await tell(room, guest)).body.startsIn, -1);
  assert.equal((await tell(room, host)).body.startsIn, 4000);
  const forgotten = await open();
  now += 11 * MINUTE;
  assert.equal((await join(forgotten)).status, 404);
});

test('a room that nobody uses stops existing, and takes everything with it', async () => {
  const room = await open();
  now += 30 * MINUTE;
  assert.equal((await tell(room, host)).status, 404);
  await rooms.look('select berneox.clean()');
  now += 3 * MINUTE;
  await open();
  for (const [name, most] of [['rooms', 1], ['seats', 1], ['calls', 2]]) assert.ok((await rooms.look(`select * from berneox.${name}`)).length <= most, name);
});

test('nothing is written while there is nothing new', async () => {
  const room = await open(), version = async () => (await rooms.look("select string_agg(xmin::text || ctid::text, ',' order by place) as v from berneox.seats where code = $1", [room]))[0].v;
  await join(room);
  await tell(room, host, { step: 1, mark: 100 });
  const written = await version();
  for (let i = 0; i < 4; i++) { now += 2 * SECOND; await tell(room, host, { step: 1, mark: 100 }); }
  assert.equal(await version(), written);
  now += 2.5 * SECOND;
  await tell(room, host, { step: 1, mark: 100 });
  assert.notEqual(await version(), written);
});

test('in a game of chess both hear the same moves in the same order', async () => {
  const room = await table();
  assert.deepEqual((await say(room, host, 0, 'e2e4')).said, ['0e2e4']);
  assert.deepEqual((await say(room, guest, 0, '')).said, ['0e2e4']);
  assert.deepEqual((await say(room, guest, 1, 'e7e5')).said, ['1e7e5']);
  // The answer got lost on the way: it is asked again, and the move is not made twice.
  const again = await say(room, guest, 1, 'e7e5');
  assert.deepEqual([again.from, again.said], [1, ['1e7e5']]);
  // Whoever has not heard the last thing hears it before adding anything.
  assert.deepEqual((await say(room, host, 1, 'resign')).said, ['1e7e5']);
  assert.deepEqual((await say(room, host, 2, 'g1f3')).said, ['0g1f3']);
  assert.deepEqual((await say(room, guest, 3, '')).said, []);
  assert.deepEqual((await rooms.look('select said from berneox.rooms where code = $1', [room]))[0].said, ['0e2e4', '1e7e5', '0g1f3']);
});

test('only what belongs to a game of chess can be said, and only at the board', async () => {
  const room = await table();
  for (const word of ['hola', 'e2e9', 'e2e4k', 'e2 e4', ' e2e4', 'e2e4\n', 'E2E4', '0e2e4', 'resign!', 'x'.repeat(3000)]) assert.equal((await tell(room, host, { heard: 0, say: word })).status, 400, word.slice(0, 9));
  for (const wrong of [{ heard: 1 }, { heard: -1 }, { heard: '0' }, { heard: 0.5 }, { heard: 1201 }]) assert.equal((await tell(room, host, { say: 'e2e4', ...wrong })).status, 400, JSON.stringify(wrong));
  const race = await open();
  await join(race); await tell(race, host); await tell(race, guest);
  assert.equal((await tell(race, host, { heard: 0, say: 'e2e4' })).status, 400, 'in a race nobody says anything');
  const alone = await open(chess);
  assert.equal((await tell(alone, host, { heard: 0, say: 'e2e4' })).status, 400, 'nobody has come yet');
  await rooms.look("update berneox.rooms set said = array_fill('0draw'::text, array[1200]) where code = $1", [room]);
  assert.deepEqual((await tell(room, host, { heard: 1200, say: 'again' })).body.error, 'long');
});

test('what makes no sense is refused', async () => {
  for (const wrong of [{ game: 4 }, { game: '3' }, { variant: 256 }, { seed: -1 }, { seed: 1.5 }, { seed: 1e99 }, { edition: 16 }, { edition: undefined }, { key: 'x' }, { key: { $gt: '' } }, { key: undefined }])
    assert.equal((await ask({ action: 'open', key: host, ...race, ...wrong })).status, 400, JSON.stringify(wrong));
  const room = await open();
  for (const wrong of [{ mark: 131_072 }, { mark: null }, { step: -1 }, { step: '4' }]) assert.equal((await tell(room, host, wrong)).status, 400, JSON.stringify(wrong));
  for (const wrong of ['', 'AAAAAA', 'bcdfgh', room + 'B', '../../x', "' or 1=1 --", ['BCDFGH'], { a: 1 }, null]) assert.equal((await tell(wrong, host)).status, 404, JSON.stringify(wrong));
  for (const action of ['constructor', '__proto__', 'OPEN', '', null, 4, ['open'], undefined]) assert.equal((await ask({ action, room, key: host })).status, 400, String(action));
  for (const body of ['[]', '"open"', '4', 'null', JSON.stringify({ action: 'open', key: host, ...race, more: Array.from({ length: 2000 }, (_, i) => i) })]) assert.equal((await ask(body)).status, 400, body.slice(0, 20));
});

test('whoever tries codes is stopped, and the others are not', async () => {
  const room = await open(), from = address => ({ 'cf-connecting-ip': address, 'x-forwarded-for': `10.0.0.${Math.random()}` });
  let stopped = 0;
  for (let i = 0; i < 80; i++) stopped += (await ask({ action: 'join', room: 'BCDFGH', key: guest, editions }, from('203.0.113.9'))).status === 429;
  assert.equal(stopped, 20);
  assert.equal((await ask({ action: 'join', room, key: guest, editions }, from('203.0.113.10'))).status, 200);
  // One home with the new addresses can use a different one each time.
  stopped = 0;
  for (let i = 0; i < 80; i++) stopped += (await ask({ action: 'join', room: 'BCDFGH', key: guest, editions }, from(`2001:db8:1:2::${i.toString(16)}`))).status === 429;
  assert.equal(stopped, 20);
  assert.ok(!JSON.stringify(await rooms.look('select * from berneox.calls')).includes('203.0.113'), 'the address is written down');
});

test('from outside there is nothing but the door', async () => {
  const [seen] = await rooms.look(`select has_schema_privilege('anon', 'berneox', 'usage') as schema,
    (select bool_or(has_table_privilege('anon', c.oid, 'select, insert, update, delete')) from pg_class c join pg_namespace n on n.oid = c.relnamespace where n.nspname = 'berneox' and c.relkind = 'r') as tables,
    (select bool_and(c.relrowsecurity) from pg_class c join pg_namespace n on n.oid = c.relnamespace where n.nspname = 'berneox' and c.relkind = 'r') as closed,
    (select bool_or(has_function_privilege('anon', p.oid, 'execute')) from pg_proc p join pg_namespace n on n.oid = p.pronamespace where n.nspname = 'berneox') as functions,
    has_function_privilege('anon', 'public.duels(jsonb)', 'execute') as door`);
  assert.deepEqual(seen, { schema: false, tables: false, closed: true, functions: false, door: true });
});

const skip = !process.env.DATABASE_URL && 'needs DATABASE_URL, a real Postgres on this machine';
test('several that sit down at once in the same room: only one of them fits', { skip }, async () => {
  for (let round = 0; round < 20; round++) {
    const room = await open(chess), keys = ['b', 'c', 'd', 'e', 'f'].map(letter => letter.repeat(32));
    const ends = await Promise.all(keys.map(key => join(room, key)));
    assert.deepEqual(ends.map(end => end.status).sort(), [200, 409, 409, 409, 409]);
    now += MINUTE;
  }
});

test('two that speak at once: one of them is told what the other said', { skip }, async () => {
  for (let round = 0; round < 20; round++) {
    const room = await table();
    const ends = await Promise.all([say(room, host, 0, 'e2e4'), say(room, guest, 0, 'resign')]);
    const [{ said }] = await rooms.look('select said from berneox.rooms where code = $1', [room]);
    assert.equal(said.length, 1);
    for (const end of ends) assert.deepEqual(end.said, said);
    now += MINUTE;
  }
});
