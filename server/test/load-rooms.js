// Many pairs playing chess at the same time, against the rooms on this same computer. It goes up by steps until something
// breaks, and in the end both must have heard the same moves. It never calls the rooms that players use.
//
//   npm run load:rooms                 with the Postgres that lives inside this program
//   DATABASE_URL=…                     with a real one of this machine
//   ROOMS_ADDRESS=http://127.0.0.1:…   with PostgREST in front of it, as in Supabase
//   npm run load:rooms -- 100 400      only those steps, in pairs that play at once
import { fork } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { Agent, request } from 'node:http';
import { serveRooms } from './rooms.js';

/** How often a phone asks while the other one thinks, and what somebody who moves fast takes: the same as in the app, or worse. */
const MEETING = 1000, ASKING = 1500, THINKING = 2000;
const MOVES = ['e2e4', 'e7e5', 'g1f3', 'b8c6', 'f1b5', 'a7a6', 'b5a4', 'g8f6'];
/** Later than this, the other one notices that the move is late. */
const MOST_WAIT = 1000, MOST_FAILURES = 0.01;
const wait = milliseconds => new Promise(done => setTimeout(done, milliseconds));

if (process.send) serve(); else await attack();

/** The rooms in a program of their own, so that they do not wait for whoever is calling them. */
async function serve() {
  const { server, close } = await serveRooms();
  process.send(server.address().port);
  process.once('message', async () => { await close(); process.exit(); });
}

async function attack() {
  const outside = process.env.ROOMS_ADDRESS && new URL(process.env.ROOMS_ADDRESS);
  if (outside && !['localhost', '127.0.0.1'].includes(outside.hostname)) throw new Error('ROOMS_ADDRESS has to be on this machine');
  const child = outside ? null : fork(new URL(import.meta.url));
  const port = outside ? outside.port : await new Promise((done, failed) => child.once('message', done).once('error', failed).once('exit', code => failed(new Error('the rooms stopped: ' + code))));
  const agent = new Agent({ keepAlive: true, maxSockets: 2000 });
  let serial = 0, calls = [], bad = 0;
  /** It has broken already: nobody has to wait for the end to know it. */
  const isBroken = () => bad > 50 && bad > calls.length * 0.05;
  const call = (from, body) => new Promise(done => {
    const began = performance.now(), text = JSON.stringify({ step: 0, mark: 0, ...body });
    const end = (status, answer) => { if (status !== 200 || performance.now() - began > MOST_WAIT * 4) bad++; calls.push({ status, ms: performance.now() - began }); done({ status, ...answer }); };
    const ask = request({ agent, host: '127.0.0.1', port, path: outside?.pathname ?? '/', method: 'POST', timeout: 8000, headers: { 'Content-Type': 'application/json', 'Content-Length': Buffer.byteLength(text), 'X-Forwarded-For': from } }, response => {
      let all = '';
      response.on('data', part => { all += part; }).on('end', () => end(response.statusCode, response.statusCode === 200 ? JSON.parse(all) : {}));
    });
    ask.on('error', () => end(0)).on('timeout', () => ask.destroy());
    ask.end(text);
  });

  /** One of the two: it waits for the other, and moves when it is its turn. @returns the moves that it has heard. */
  async function play(from, room, key, seat) {
    let answer = { startsIn: -1 };
    for (let tries = 0; !(answer.startsIn >= 0) && tries < 20 && !isBroken(); tries++) {
      await wait(MEETING * (0.5 + Math.random()));
      answer = await call(from, { action: 'tell', room, key, ready: true });
    }
    if (!(answer.startsIn >= 0)) return [];
    await wait(answer.startsIn);
    const said = [];
    for (let tries = 0; said.length < MOVES.length && tries < 60 && !isBroken(); tries++) {
      const mine = said.length % 2 === seat;
      await wait(mine ? THINKING * (0.5 + Math.random()) : ASKING);
      answer = await call(from, { action: 'tell', room, key, ready: true, heard: said.length, say: mine ? MOVES[said.length] : '' });
      if (answer.status === 200) said.push(...answer.said);
    }
    return said;
  }

  /** @returns whether both have the same game. */
  async function pair() {
    // Each home has its own connection.
    const home = serial++, from = `10.${home >> 16 & 255}.${home >> 8 & 255}.${home & 255}`, keys = [0, 1].map(() => randomBytes(16).toString('hex'));
    // All together they cannot open more than 600 rooms in a minute, so there are as many as the longest wait lets in.
    await wait(Math.random() * Math.max(3000, wantedNow * 110));
    let opened = { status: 0 }, joined = { status: 0 };
    for (let tries = 0; opened.status !== 200 && tries < 3; tries++) opened = await call(from, { action: 'open', key: keys[0], game: 3, variant: 1, seed: home % 65_536, edition: 1 });
    if (opened.status !== 200) return false;
    for (let tries = 0; joined.status !== 200 && tries < 5 && !isBroken(); tries++) joined = await call(from, { action: 'join', room: opened.room, key: keys[1], editions: [1, 1, 1, 1] });
    if (joined.status !== 200) return false;
    const heard = await Promise.all(keys.map((key, seat) => play(from, opened.room, key, seat)));
    return heard.every(said => said.join() === MOVES.map((move, i) => i % 2 + move).join());
  }

  console.log(`${outside ? 'Con PostgREST y Postgres' : process.env.DATABASE_URL ? 'Con Postgres' : 'Con el Postgres de las pruebas'}. Simulado en este ordenador.`);
  console.log('parejas  llamadas/s  p50 ms  p95 ms  p99 ms   peor  fallos  sin la misma partida');
  const wanted = process.argv.slice(2).map(Number).filter(Boolean);
  let best = 0, broken = null, lost = 0, wantedNow = 0;
  for (const pairs of wanted.length ? wanted : [50, 200, 500]) {
    [calls, bad, wantedNow] = [[], 0, pairs];
    const began = performance.now(), ends = await Promise.all(Array.from({ length: pairs }, pair)), took = (performance.now() - began) / 1000;
    const times = calls.map(each => each.ms).sort((a, b) => a - b), at = share => Math.round(times[Math.min(times.length - 1, Math.floor(times.length * share))]);
    const failed = calls.filter(each => each.status !== 200), alone = ends.filter(end => !end).length;
    console.log([String(pairs).padStart(7), (calls.length / took).toFixed(0).padStart(11), ...[0.5, 0.95, 0.99, 1].map(share => String(at(share)).padStart(7)), String(failed.length).padStart(7), String(alone).padStart(10)].join(' '));
    if (isBroken() || at(0.95) > MOST_WAIT || failed.length > calls.length * MOST_FAILURES) { broken = pairs; break; }
    lost += alone;
    best = pairs;
  }
  console.log(broken ? `Aguanta ${best} parejas a la vez y se rompe con ${broken}.` : `Aguanta ${best} parejas a la vez sin romperse.`);
  agent.destroy();
  child?.send('finish');
  // Before the breaking point, nobody may be left with another game.
  process.exitCode = lost ? 1 : 0;
}
