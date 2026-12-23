// A crowd that does not exist, against this same server on this same computer. It goes up by steps until something
// breaks, and then counts the billetes one by one: none may be lost nor given twice. Google is pretended, with the
// time that it usually takes. It never calls the server that players use. How to run it: README.md.
//
//   npm run load                the server alone, with the accounts in memory
//   npm run load -- 100 400     only those steps, in calls per second
import { fork } from 'node:child_process';
import { createSign, generateKeyPairSync } from 'node:crypto';
import { Agent, createServer, request } from 'node:http';
import { availableParallelism } from 'node:os';
import { OAuth2Client } from 'google-auth-library';
import { createIdentity } from '../src/google.js';
import { createHandler } from '../src/http.js';
import { createJobs } from '../src/jobs.js';
import { createLimit } from '../src/limit.js';
import { MOST_CALLS, PRODUCTS, createTickets, ownerOf } from '../src/tickets.js';
import { pretendQueue, pretendStore } from './pretend.js';

const CLIENT = 'berneox-load', PLAYERS = 4000, SECONDS = 5;
/** The point at which players notice. */
const MOST_WAIT = 1000, MOST_FAILURES = 0.01;
const onFirestore = Boolean(process.env.FIRESTORE_EMULATOR_HOST);
const wait = milliseconds => new Promise(done => setTimeout(done, milliseconds));

const start = (count, settings) => Promise.all(Array.from({ length: count }, () => new Promise((done, failed) => {
  const child = fork(new URL(import.meta.url), { env: { ...process.env, LOAD: JSON.stringify(settings) } });
  child.once('message', ({ port }) => done({ child, port })).once('error', failed).once('exit', code => failed(new Error('an instance stopped: ' + code)));
})));

if (process.send) serve(); else await attack();

/** One instance of the server, as Google would start it: its own process, with nothing shared but the data base. */
async function serve() {
  const { certificate, project } = JSON.parse(process.env.LOAD);
  const client = new OAuth2Client();
  client.getFederatedSignonCertsAsync = async () => ({ certs: { load: certificate } });
  let store = pretendStore();
  if (onFirestore) {
    const { initializeApp } = await import('firebase-admin/app');
    const { getFirestore } = await import('firebase-admin/firestore');
    const { createStore } = await import('../src/store.js');
    store = createStore(getFirestore(initializeApp({ projectId: project })));
  }
  const finished = new Set();
  const play = {
    // The token of a pretended purchase says what it is, so that every instance knows the same.
    async purchase(token) {
      await wait(80 + Math.random() * 120);
      const [, owner, product] = token.split('.');
      return { purchaseStateContext: { purchaseState: 'PURCHASED' }, obfuscatedExternalAccountId: owner, productLineItem: [{ productId: product, productOfferDetails: { quantity: 1, refundableQuantity: 1 } }] };
    },
    async consume(product, token) {
      await wait(80 + Math.random() * 120);
      // One of each ten fails, to see that the queue insists.
      if (Math.random() < 0.1) throw new Error('Google Play is busy');
      finished.add(token);
    }
  };
  const queue = pretendQueue(createJobs({ play, store }), { attempts: 12, wait: 20 });
  const problems = {};
  console.error = (...what) => { const key = what.slice(1).join(' ').slice(0, 120); problems[key] = (problems[key] ?? 0) + 1; };
  const server = createServer(createHandler(createTickets({ identity: createIdentity(CLIENT, client), play, store, queue, allow: createLimit(MOST_CALLS) })));
  server.listen(0, '127.0.0.1', () => process.send({ port: server.address().port }));
  process.on('message', async () => {
    await queue.finished();
    process.send({ finished: [...finished], problems, memory: Math.round(process.memoryUsage().rss / 1048576) }, () => process.exit());
  });
}

async function attack() {
  const { privateKey, publicKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
  const certificate = publicKey.export({ type: 'spki', format: 'pem' });
  const instances = await start(onFirestore ? Math.max(2, Math.min(3, availableParallelism() - 2)) : 1, { certificate, project: 'demo-load-' + Date.now().toString(36) });
  const agent = new Agent({ keepAlive: true, maxSockets: 2000 });
  const sign = payload => {
    const text = [{ alg: 'RS256', kid: 'load', typ: 'JWT' }, payload].map(part => Buffer.from(JSON.stringify(part)).toString('base64url')).join('.');
    return text + '.' + createSign('RSA-SHA256').update(text).sign(privateKey, 'base64url');
  };
  const now = Math.floor(Date.now() / 1000);
  const players = Array.from({ length: PLAYERS }, (_, i) => ({
    owner: ownerOf('load-' + i), idToken: sign({ iss: 'https://accounts.google.com', aud: CLIENT, sub: 'load-' + i, iat: now, exp: now + 3600 }),
    // The phone: what it has heard of its account, and the billetes that it has used of those.
    account: '', known: 0, used: 0, points: 0,
    // What the server has to know at the end: every payment, and at least the used ones that it answered for.
    bought: 0, passes: false, paid: [], unanswered: [], told: 0,
    calls: 0, minute: 0
  }));

  let turn = 0, serial = 0;
  const call = (idToken, body) => new Promise(done => {
    const began = performance.now(), text = typeof body === 'string' ? body : JSON.stringify(body);
    const end = (status, answer) => done({ status, answer, ms: performance.now() - began });
    const ask = request({ agent, host: '127.0.0.1', port: instances[turn++ % instances.length].port, method: 'POST', timeout: 15_000, headers: { 'Content-Type': 'application/json', 'Content-Length': Buffer.byteLength(text), Authorization: 'Bearer ' + idToken } }, response => {
      let all = '';
      response.on('data', part => { all += part; }).on('end', () => end(response.statusCode, all));
    });
    ask.on('error', () => end(0)).on('timeout', () => ask.destroy());
    ask.end(text);
  });
  /** What the app does: it says what it has used of the account that it knows of, and learns from the answer. */
  async function ask(player, action, purchase) {
    const minute = Math.floor(Date.now() / 60_000), said = { account: player.account, spent: player.used };
    player.calls = player.minute === minute ? player.calls + 1 : 1;
    player.minute = minute;
    const answer = await call(player.idToken, { action, purchase, ...said, points: player.points });
    if (answer.status !== 200) return answer;
    const got = JSON.parse(answer.answer);
    if (got.bought >= player.known) Object.assign(player, { account: got.account, known: got.bought });
    if (said.account === got.account) player.told = Math.max(player.told, said.spent);
    return answer;
  }

  /** What one call of the crowd is. @returns the calls that were made, and whether each was answered as it should. */
  async function act() {
    const player = players[Math.floor(Math.random() * PLAYERS)], luck = Math.random();
    if (luck < 0.03) return [{ ...await call(player.idToken.slice(0, -8) + 'AAAAAAAA', { action: 'balance' }), right: 401 }];
    if (luck < 0.05) return [{ ...await call(player.idToken, '{"action":"balance","spent":-5}'), right: 400 }];
    if (luck < 0.17) {
      const names = Object.keys(PRODUCTS).filter(name => !PRODUCTS[name].pass || !player.passes);
      const product = names[Math.floor(Math.random() * names.length)], purchase = `load${serial++}.${player.owner}.${product}`;
      if (PRODUCTS[product].pass) player.passes = true;
      player.bought += PRODUCTS[product].tickets ?? 0;
      player.paid.push(purchase);
      // An impatient phone, or a bad connection: the same payment two or three times at once.
      const answers = await Promise.all(Array.from({ length: Math.random() < 0.3 ? 2 + Math.floor(Math.random() * 2) : 1 }, () => ask(player, 'buy', purchase)));
      if (!answers.some(answer => answer.status === 200)) player.unanswered.push(purchase);
      return answers.map(answer => ({ ...answer, right: 200 }));
    }
    player.points += 5;
    if (player.known > player.used) player.used++;
    return [{ ...await ask(player, 'balance'), right: 200 }];
  }

  /** They come when they come, whether or not those before have been answered: so does a real crowd. */
  async function crowd(rate, seconds) {
    const acts = [], began = performance.now();
    for (let sent = 0; performance.now() - began < seconds * 1000;) {
      const due = Math.floor((performance.now() - began) / 1000 * rate);
      for (; sent < due; sent++) acts.push(act());
      await wait(4);
    }
    return (await Promise.all(acts)).flat();
  }

  console.log(`${onFirestore ? 'Con el emulador de Firestore' : 'Con las cuentas en memoria'}, ${instances.length} instancia(s), ${PLAYERS} cuentas. Simulado en este ordenador.`);
  console.log('por segundo  atendidas  p50 ms  p95 ms  p99 ms   peor  fallos');
  // The first calls to a server that has just started are slower. They count for the accounts, but not for the times.
  await crowd(50, 3);
  const wanted = process.argv.slice(2).map(Number).filter(Boolean);
  let best = 0, broken = null;
  for (const rate of wanted.length ? wanted : onFirestore ? [50, 200, 800, 1600, 3200] : [200, 800, 3200, 6400, 12_800]) {
    const began = performance.now(), calls = await crowd(rate, SECONDS), took = (performance.now() - began) / 1000;
    const times = calls.map(each => each.ms).sort((a, b) => a - b), at = share => Math.round(times[Math.min(times.length - 1, Math.floor(times.length * share))]);
    const failed = calls.filter(each => each.status !== each.right), kinds = {};
    for (const each of failed) kinds[each.status] = (kinds[each.status] ?? 0) + 1;
    console.log([String(rate).padStart(11), (calls.length / took).toFixed(0).padStart(10), ...[0.5, 0.95, 0.99, 1].map(share => String(at(share)).padStart(7)), '  ' + (failed.length ? `${failed.length} de ${calls.length} ${JSON.stringify(kinds)}` : '0')].join(' '));
    if (at(0.95) > MOST_WAIT || failed.length > calls.length * MOST_FAILURES) { broken = rate; break; }
    best = rate;
    await wait(300);
  }
  console.log(broken ? `Aguanta ${best} por segundo y se rompe a ${broken}.` : `Aguanta ${best} por segundo sin romperse.`);

  // Each account has so many calls in a minute, and those of the crowd are not a reason to refuse the ones that count.
  const minute = Math.floor(Date.now() / 60_000);
  if (players.some(player => player.minute === minute && player.calls + player.unanswered.length + 2 > MOST_CALLS)) await wait(60_000 - Date.now() % 60_000 + 200);
  let wrong = 0, again = 0;
  const check = async player => {
    // Only what nobody answered is sent again, as the app does when it opens. If anything else is missing, it was lost.
    for (const purchase of player.unanswered) { again++; await ask(player, 'buy', purchase); }
    // Another phone of the same account, which has used none, has to hear of all of them.
    const answer = await call(player.idToken, { action: 'balance', account: player.account, spent: 0 }), got = answer.status === 200 ? JSON.parse(answer.answer) : null;
    if (got && got.bought === player.bought && ('pase_1' in got.passes) === player.passes && got.spent >= player.told && got.spent <= player.used) return;
    if (++wrong < 4) console.log('  mal:', answer.status, answer.answer, 'debía tener', player.bought, player.passes, 'y usados entre', player.told, 'y', player.used);
  };
  const buyers = players.filter(player => player.paid.length);
  for (let i = 0; i < buyers.length; i += 40) await Promise.all(buyers.slice(i, i + 40).map(check));

  const ends = await Promise.all(instances.map(({ child }) => new Promise(done => { child.once('message', done); child.send('finish'); })));
  agent.destroy();
  const finished = new Set(ends.flatMap(end => end.finished)), left = buyers.flatMap(player => player.paid).filter(purchase => !finished.has(purchase)).length;
  console.log(`${buyers.length} cuentas con ${buyers.reduce((sum, player) => sum + player.paid.length, 0)} pagos y ${buyers.reduce((sum, player) => sum + player.used, 0)} billetes usados: ${wrong} mal contadas. ${again} pagos que nadie contestó, enviados otra vez. ${left} sin terminar en Google.`);
  console.log(`Memoria de cada instancia: ${ends.map(end => end.memory + ' MB').join(', ')}.`);
  for (const [problem, times] of Object.entries(Object.assign({}, ...ends.map(end => end.problems)))) console.log(`  ${times} × ${problem}`);
  process.exitCode = wrong || left ? 1 : 0;
}
