// What stands for Google and for the data base in the tests. Nothing here travels to the server.
import { createServer } from 'node:http';
import { LIMITS, createDuels } from '../src/duels.js';
import { createHandler } from '../src/http.js';
import { createJobs } from '../src/jobs.js';
import { createLimit } from '../src/limit.js';
import { MOST_CALLS, Refusal, createTickets, settled } from '../src/tickets.js';

/** A Google Play whose purchases are written by the test, with the shape that the real one documents. */
export function pretendPlay() {
  const purchases = new Map();
  return {
    purchases, consumed: [], broken: false,
    pay(token, owner, product, more = {}) {
      purchases.set(token, {
        orderId: 'GPA.0000-0000-' + purchases.size, obfuscatedExternalAccountId: owner, purchaseStateContext: { purchaseState: 'PURCHASED' },
        productLineItem: [{ productId: product, productOfferDetails: { quantity: 1, refundableQuantity: 1, consumptionState: 'CONSUMPTION_STATE_YET_TO_BE_CONSUMED' } }], ...more
      });
    },
    async purchase(token) {
      if (this.broken) throw new Error('Google Play does not answer');
      return purchases.get(token) ?? null;
    },
    async consume(product, token) {
      if (this.broken) throw new Error('Google Play does not answer');
      purchases.get(token).productLineItem.find(i => i.productId === product).productOfferDetails.consumptionState = 'CONSUMPTION_STATE_CONSUMED';
      this.consumed.push(token);
    }
  };
}

/** The same as the store of Firestore, in memory. */
export function pretendStore() {
  const accounts = new Map(), purchases = new Map();
  let made = 0;
  return {
    accounts, purchases,
    async settle(owner, claims) {
      const mine = accounts.get(owner), next = settled(owner, mine, claims);
      if (mine) mine.said = { [mine.id]: { spent: next.spent, ...next.passes } };
      return next;
    },
    async credit(owner, key, { tickets, passes, left }) {
      const paid = purchases.get(key), mine = accounts.get(owner);
      if (paid) {
        if (paid.account !== mine?.id) throw new Refusal(409, 'other-account');
        return true;
      }
      if (!tickets && passes.every(pass => mine?.passes.includes(pass))) return false;
      const now = mine ?? { id: 'account-' + ++made, bought: 0, passes: [] };
      now.bought += tickets;
      now.passes = [...new Set([...now.passes, ...passes])];
      accounts.set(owner, now);
      purchases.set(key, { account: now.id, left });
      return true;
    },
    async finished(key) {
      delete purchases.get(key).left;
    },
    async *unfinished() {
      yield [...purchases].filter(([, { left }]) => left).map(([key, { left }]) => ({ key, ...left }));
    },
    async forget(owner) {
      accounts.delete(owner);
    }
  };
}

/** Cloud Tasks in small: it does each job after the answer, and tries again those that fail. */
export function pretendQueue(jobs, { attempts = 5, wait = 5 } = {}) {
  const left = new Set();
  return {
    broken: false, tries: 0,
    async add(job, data) {
      if (this.broken) throw new Error('the queue does not answer');
      const copy = JSON.parse(JSON.stringify(data));
      const work = (async () => {
        for (let i = 0; i < attempts; i++) {
          await new Promise(done => setTimeout(done, wait));
          this.tries++;
          try { return await jobs[job](copy); } catch { /* tried again */ }
        }
      })().finally(() => left.delete(work));
      left.add(work);
    },
    async finished() { while (left.size) await Promise.all(left); }
  };
}

/** Tokens of the tests are "player-1", "player-2"… Any other one is false. */
export const pretendIdentity = async token => /^player-\d+$/.test(token) ? 'number-of-' + token : null;

export async function pretendServer({ store = pretendStore(), play = pretendPlay(), identity = pretendIdentity, allow = createLimit(MOST_CALLS) } = {}) {
  const jobs = createJobs({ play, store }), queue = pretendQueue(jobs);
  const server = createServer(createHandler(createTickets({ identity, play, store, queue, allow })));
  await new Promise(ready => server.listen(0, '127.0.0.1', ready));
  const address = `http://127.0.0.1:${server.address().port}/`;
  const ask = async (player, body, more = {}) => {
    const response = await fetch(address, {
      method: 'POST', headers: { 'Content-Type': 'application/json', ...(player ? { Authorization: 'Bearer ' + player } : {}) }, body: typeof body === 'string' ? body : JSON.stringify(body), ...more
    });
    return { status: response.status, headers: response.headers, body: await response.json() };
  };
  return { server, address, ask, store, play, jobs, queue, close: () => new Promise(done => server.close(done)) };
}

/** The same as the rooms of Firestore, in memory. */
export function pretendRooms() {
  const rooms = new Map();
  return {
    rooms, writes: 0,
    async open(code, room) {
      if (rooms.has(code)) return false;
      rooms.set(code, structuredClone(room));
      this.writes++;
      return true;
    },
    async change(code, change) {
      const room = rooms.get(code), next = change(room);
      if (next !== room) {
        rooms.set(code, structuredClone(next));
        this.writes++;
      }
      return next;
    }
  };
}

/** A server that only has the rooms. The rehearsals of the app play against it (tools/playtest). */
export async function pretendDuels({ rooms = pretendRooms(), now = Date.now, limits = LIMITS, port = 0 } = {}) {
  const each = Object.fromEntries(Object.entries(limits).map(([what, most]) => [what, createLimit(most, now)]));
  const server = createServer(createHandler(createDuels({ rooms, now, allow: (what, from) => each[what](from) })));
  await new Promise(ready => server.listen(port, '127.0.0.1', ready));
  const address = `http://127.0.0.1:${server.address().port}/`;
  const ask = async (body, headers = {}) => {
    const response = await fetch(address, { method: 'POST', headers: { 'Content-Type': 'application/json', ...headers }, body: JSON.stringify(body) });
    return { status: response.status, body: await response.json() };
  };
  return { server, address, ask, rooms, close: () => new Promise(done => server.close(done)) };
}
