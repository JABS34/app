// What stands for Google and for the data base in the tests. Nothing here travels to the server.
import { createServer } from 'node:http';
import { createHandler } from '../src/http.js';
import { Refusal, createTickets, credited, settled } from '../src/tickets.js';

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
      purchases.get(token).productLineItem.find(i => i.productId === product).productOfferDetails.consumptionState = 'CONSUMPTION_STATE_CONSUMED';
      this.consumed.push(token);
    }
  };
}

/** The same rules as the store of Firestore, in memory. */
export function pretendStore() {
  const accounts = new Map(), purchases = new Map(), calls = new Map();
  return {
    accounts, purchases, calls,
    async allow(owner, most) {
      calls.set(owner, (calls.get(owner) ?? 0) + 1);
      return calls.get(owner) <= most;
    },
    async settle(owner, spent) {
      const next = settled(accounts.get(owner), spent);
      if (accounts.has(owner)) accounts.set(owner, next);
      return next;
    },
    async credit(owner, key, { tickets, spent }) {
      const before = purchases.get(key);
      if (before && before.owner !== owner) throw new Refusal(409, 'other-account');
      const next = before ? settled(accounts.get(owner), spent) : credited(accounts.get(owner), tickets, spent);
      accounts.set(owner, next);
      if (!before) purchases.set(key, { owner, tickets });
      return next;
    },
    async forget(owner) {
      accounts.delete(owner);
      for (const each of purchases.values()) if (each.owner === owner) each.owner = null;
    }
  };
}

/** Tokens of the tests are "player-1", "player-2"… Any other one is false. */
export const pretendIdentity = async token => /^player-\d+$/.test(token) ? 'number-of-' + token : null;

export async function pretendServer(store = pretendStore(), play = pretendPlay()) {
  const server = createServer(createHandler(createTickets({ identity: pretendIdentity, play, store })));
  await new Promise(ready => server.listen(0, '127.0.0.1', ready));
  const address = `http://127.0.0.1:${server.address().port}/`;
  const ask = async (player, body, more = {}) => {
    const response = await fetch(address, {
      method: 'POST', headers: { 'Content-Type': 'application/json', ...(player ? { Authorization: 'Bearer ' + player } : {}) }, body: typeof body === 'string' ? body : JSON.stringify(body), ...more
    });
    return { status: response.status, headers: response.headers, body: await response.json() };
  };
  return { server, address, ask, store, play, close: () => new Promise(done => server.close(done)) };
}
