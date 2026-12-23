// What stands for Google and for the data base in the tests. Nothing here travels to the server.
import { createServer } from 'node:http';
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
  return {
    accounts, purchases,
    async settle(owner, claims) {
      const next = settled(accounts.get(owner), claims);
      if (accounts.has(owner)) accounts.set(owner, next);
      return next;
    },
    async credit(owner, key, gives) {
      const before = purchases.get(key);
      if (before && before.owner !== owner) throw new Refusal(409, 'other-account');
      if (!before) {
        const { bought = 0, spent = 0, passes = {} } = accounts.get(owner) ?? {};
        purchases.set(key, { owner });
        accounts.set(owner, { bought: bought + gives.tickets, spent, passes: { ...Object.fromEntries(gives.passes.map(pass => [pass, 0])), ...passes } });
      }
      return this.settle(owner, gives.claims);
    },
    async forget(owner) {
      accounts.delete(owner);
    },
    async erase(owner) {
      for (const each of purchases.values()) if (each.owner === owner) each.owner = null;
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
  const queue = pretendQueue(createJobs({ play, store }));
  const server = createServer(createHandler(createTickets({ identity, play, store, queue, allow })));
  await new Promise(ready => server.listen(0, '127.0.0.1', ready));
  const address = `http://127.0.0.1:${server.address().port}/`;
  const ask = async (player, body, more = {}) => {
    const response = await fetch(address, {
      method: 'POST', headers: { 'Content-Type': 'application/json', ...(player ? { Authorization: 'Bearer ' + player } : {}) }, body: typeof body === 'string' ? body : JSON.stringify(body), ...more
    });
    return { status: response.status, headers: response.headers, body: await response.json() };
  };
  return { server, address, ask, store, play, queue, close: () => new Promise(done => server.close(done)) };
}
