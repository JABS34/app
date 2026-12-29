// Many pairs playing at the same time, against this same server on this same computer. It goes up by steps until something
// breaks, and in the end each one must have heard what the other one did. It never calls the server that players use.
//
//   npm run load:rooms                the server alone, with the rooms in memory
//   npm run load:rooms -- 100 400     only those steps, in pairs that play at once
import { fork } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { Agent, request } from 'node:http';
import { availableParallelism } from 'node:os';
import { pretendDuels } from './pretend.js';

/** How often a phone speaks: the same as DuelRoom in the app. */
const MEETING = 1000, PLAYING = 3000, PLAYED = 9000;
/** Later than this, the race of the other one is seen to jump. */
const MOST_WAIT = 1000, MOST_FAILURES = 0.01;
const onFirestore = Boolean(process.env.FIRESTORE_EMULATOR_HOST);
const wait = milliseconds => new Promise(done => setTimeout(done, milliseconds));

if (process.send) serve(); else await attack();

/** One instance of the server, with nothing shared but the data base. */
async function serve() {
  let rooms;
  if (onFirestore) {
    const { initializeApp } = await import('firebase-admin/app');
    const { getFirestore } = await import('firebase-admin/firestore');
    const { createRooms } = await import('../src/rooms.js');
    rooms = createRooms(getFirestore(initializeApp({ projectId: process.env.PROJECT })));
  }
  const problems = {};
  console.error = (...what) => { const key = what.slice(1).join(' ').slice(0, 120); problems[key] = (problems[key] ?? 0) + 1; };
  const { server } = await pretendDuels({ rooms });
  process.send({ port: server.address().port });
  process.on('message', () => process.send({ problems, memory: Math.round(process.memoryUsage().rss / 1048576) }, () => process.exit()));
}

async function attack() {
  const count = onFirestore ? Math.max(2, Math.min(3, availableParallelism() - 2)) : 1, PROJECT = 'demo-rooms-' + Date.now().toString(36);
  const instances = await Promise.all(Array.from({ length: count }, () => new Promise((done, failed) => {
    const child = fork(new URL(import.meta.url), { env: { ...process.env, PROJECT } });
    child.once('message', ({ port }) => done({ child, port })).once('error', failed).once('exit', code => failed(new Error('an instance stopped: ' + code)));
  })));
  const agent = new Agent({ keepAlive: true, maxSockets: 2000 });
  let turn = 0, serial = 0, calls = [], bad = 0;
  /** It has broken already: nobody has to wait for the end to know it. */
  const isBroken = () => bad > 50 && bad > calls.length * 0.05;
  const call = (from, body) => new Promise(done => {
    const began = performance.now(), text = JSON.stringify(body);
    const end = (status, answer) => { if (status !== 200 || performance.now() - began > MOST_WAIT * 4) bad++; calls.push({ status, ms: performance.now() - began }); done({ status, ...answer }); };
    const ask = request({ agent, host: '127.0.0.1', port: instances[turn++ % count].port, method: 'POST', timeout: 8000, headers: { 'Content-Type': 'application/json', 'Content-Length': Buffer.byteLength(text), 'X-Forwarded-For': from } }, response => {
      let all = '';
      response.on('data', part => { all += part; }).on('end', () => end(response.statusCode, response.statusCode === 200 ? JSON.parse(all) : {}));
    });
    ask.on('error', () => end(0)).on('timeout', () => ask.destroy());
    ask.end(text);
  });

  /** One of the two: it waits for the other, plays, and stays until it knows how the other one ended. @returns what it heard. */
  async function play(from, room, key, last) {
    let answer = { startsIn: -1 };
    for (let tries = 0; answer.startsIn < 0 && tries < 20 && !isBroken(); tries++) {
      await wait(MEETING * (0.5 + Math.random()));
      answer = await call(from, { action: 'tell', room, key, step: 0, mark: 0, ready: true, done: false });
      answer.startsIn ??= -1;
    }
    if (answer.startsIn < 0) return null;
    await wait(answer.startsIn);
    const began = performance.now();
    for (let step = 1; performance.now() - began < PLAYED && !isBroken(); step++) {
      await wait(PLAYING * (0.9 + Math.random() * 0.2));
      await call(from, { action: 'tell', room, key, step, mark: Math.min(last, step * 100), ready: true, done: false });
    }
    for (let tries = 0; tries < 12 && !isBroken(); tries++) {
      answer = await call(from, { action: 'tell', room, key, step: 100, mark: last, ready: true, done: true });
      if (answer.status === 200 && answer.done) return answer.mark;
      await wait(PLAYING);
    }
    return null;
  }

  /** @returns whether each one heard the last word of the other. */
  async function pair() {
    // Each home has its own connection, and it speaks to whichever instance is free.
    const home = serial++, from = `10.${home >> 16 & 255}.${home >> 8 & 255}.${home & 255}`, keys = [0, 1].map(() => randomBytes(16).toString('hex'));
    const marks = [0, 1].map(() => 400 + Math.floor(Math.random() * 100_000));
    await wait(Math.random() * 3000);
    let opened = await call(from, { action: 'open', key: keys[0], game: 1, variant: 0, seed: home % 65_536, edition: 1 });
    if (opened.status !== 200) opened = await call(from, { action: 'open', key: keys[0], game: 1, variant: 0, seed: home % 65_536, edition: 1 });
    if (opened.status !== 200) return false;
    let joined = { status: 0 };
    for (let tries = 0; joined.status !== 200 && tries < 5 && !isBroken(); tries++) joined = await call(from, { action: 'join', room: opened.room, key: keys[1], editions: [1, 1, 1, 1, 1] });
    if (joined.status !== 200) return false;
    const heard = await Promise.all(keys.map((key, i) => play(from, opened.room, key, marks[i])));
    return heard[0] === marks[1] && heard[1] === marks[0];
  }

  console.log(`${onFirestore ? 'Con el emulador de Firestore' : 'Con las salas en memoria'}, ${count} instancia(s). Simulado en este ordenador.`);
  console.log('parejas  llamadas/s  p50 ms  p95 ms  p99 ms   peor  fallos  sin saber del otro');
  const wanted = process.argv.slice(2).map(Number).filter(Boolean);
  let best = 0, broken = null, lost = 0;
  for (const pairs of wanted.length ? wanted : onFirestore ? [50, 200, 500, 1000, 2000] : [500, 2000, 5000, 10_000]) {
    [calls, bad] = [[], 0];
    const began = performance.now(), ends = await Promise.all(Array.from({ length: pairs }, pair)), took = (performance.now() - began) / 1000;
    const times = calls.map(each => each.ms).sort((a, b) => a - b), at = share => Math.round(times[Math.min(times.length - 1, Math.floor(times.length * share))]);
    const failed = calls.filter(each => each.status !== 200), alone = ends.filter(end => !end).length;
    console.log([String(pairs).padStart(7), (calls.length / took).toFixed(0).padStart(11), ...[0.5, 0.95, 0.99, 1].map(share => String(at(share)).padStart(7)), String(failed.length).padStart(7), String(alone).padStart(10)].join(' '));
    if (isBroken() || at(0.95) > MOST_WAIT || failed.length > calls.length * MOST_FAILURES) { broken = pairs; break; }
    lost += alone;
    best = pairs;
  }
  console.log(broken ? `Aguanta ${best} parejas a la vez y se rompe con ${broken}.` : `Aguanta ${best} parejas a la vez sin romperse.`);
  const ends = await Promise.all(instances.map(({ child }) => new Promise(done => { child.once('message', done); child.send('finish'); })));
  agent.destroy();
  console.log(`Memoria de cada instancia: ${ends.map(end => end.memory + ' MB').join(', ')}.`);
  for (const [problem, times] of Object.entries(Object.assign({}, ...ends.map(end => end.problems)))) console.log(`  ${times} × ${problem}`);
  // Before the breaking point, nobody may be left without knowing how the other one ended.
  process.exitCode = lost ? 1 : 0;
}
