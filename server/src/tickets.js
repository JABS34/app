import { createHash } from 'node:crypto';
import { timed } from './traces.js';

/** What each product of Google Play gives. The app shows the same, but only this counts. */
export const PRODUCTS = Object.freeze({
  billetes_5: { tickets: 5 }, billetes_15: { tickets: 15 }, billetes_40: { tickets: 40 }, pase_1: { pass: true }
});
/** The pass that the points sent by the app belong to. */
export const SEASON = 'pase_1';
/** Calls of one account in a minute. Somebody who plays does not get near it. */
export const MOST_CALLS = 30;
const MOST = 100_000;

/** Something that the caller has to hear, with its HTTP status. */
export class Refusal extends Error {
  constructor(status, code) {
    super(code);
    this.status = status;
    this.code = code;
  }
}

/**
 * The name that an account has here and in Google Play. It comes from the number that Google gives to each
 * account, but neither the number nor the mail nor the name are kept.
 */
export const ownerOf = subject => digest('berneox:' + subject);
export const digest = text => createHash('sha256').update(text).digest('base64url');

/**
 * @param identity (idToken) => the number of the account, or null when Google did not sign the token for BERNEOX
 * @param play     asks Google Play: purchase(token)
 * @param store    keeps the accounts: settle, credit and forget
 * @param queue    leaves for later what nobody has to wait for: add(job, data)
 * @param allow    (owner) => whether this account can still call in this minute
 */
export function createTickets({ identity, play, store, queue, allow, now = Date.now }) {
  const running = new Map();

  return async ({ idToken, body }) => {
    const subject = idToken ? await timed('identity', () => identity(idToken)) : null;
    if (!subject) throw new Refusal(401, 'account');
    const owner = ownerOf(subject);
    if (!allow(owner)) throw new Refusal(429, 'slow-down');
    switch (body.action) {
      case 'balance': return describe(owner, await timed('settle', () => store.settle(owner, claimsOf(body))));
      case 'buy': {
        const token = body.purchase;
        if (typeof token !== 'string' || !/^[\w.-]{16,2000}$/.test(token)) throw new Refusal(400, 'purchase');
        const claims = claimsOf(body), key = digest(token);
        return describe(owner, await once(owner + key, () => buy(owner, token, key, claims)));
      }
      case 'forget':
        // The account goes now. Its payments, however many, lose their owner in the queue.
        await queue.add('erase', { owner, before: now() });
        await timed('forget', () => store.forget(owner));
        return describe(owner, settled());
      default: throw new Refusal(400, 'action');
    }
  };

  /** A phone that insists does not make the same work be done twice at the same time. */
  function once(key, work) {
    if (!running.has(key)) running.set(key, work().finally(() => running.delete(key)));
    return running.get(key);
  }

  async function buy(owner, token, key, claims) {
    // Nothing that the phone says about the purchase is believed: product, state and account come from Google.
    const purchase = await timed('google-play', () => play.purchase(token));
    if (!purchase) throw new Refusal(404, 'unknown-purchase');
    const state = purchase.purchaseStateContext?.purchaseState;
    if (state === 'PENDING') throw new Refusal(402, 'pending');
    if (state !== 'PURCHASED') throw new Refusal(410, 'not-paid');
    if (purchase.obfuscatedExternalAccountId !== owner) throw new Refusal(409, 'other-account');
    const items = purchase.productLineItem ?? [], gives = { tickets: 0, passes: [] };
    for (const item of items) {
      const product = Object.hasOwn(PRODUCTS, item.productId) ? PRODUCTS[item.productId] : null;
      if (!product) throw new Refusal(422, 'unknown-product');
      const details = item.productOfferDetails ?? {};
      // Given back in part or whole before it got here: only what is still paid counts.
      const paid = details.refundableQuantity ?? details.quantity ?? 1;
      if (product.pass && paid > 0) gives.passes.push(item.productId);
      else if (product.tickets) gives.tickets += product.tickets * paid;
    }
    if (!gives.tickets && !gives.passes.length) throw new Refusal(410, 'not-paid');

    const account = await timed('credit', () => store.credit(owner, key, {
      ...gives, claims, order: purchase.orderId ?? null, product: items[0].productId, test: Boolean(purchase.testPurchaseContext)
    }));
    // Google keeps the money for good, and lets the same thing be bought again, once it hears that it was given.
    // The player does not wait for that. If not even the queue answers, the phone sends the purchase again the
    // next time, and nothing is added twice.
    const left = items.filter(item => item.productOfferDetails?.consumptionState !== 'CONSUMPTION_STATE_CONSUMED');
    await Promise.all(left.map(item => queue.add('finish', { product: item.productId, token })))
      .catch(error => console.error('berneox', 'queue', error.code ?? error.name));
    return account;
  }
}

/** What an account has, with what the phone says about it. */
export const settled = (account, claims) => {
  const bought = Math.min(MOST, account?.bought ?? 0);
  const passes = { ...account?.passes };
  // The points only change how things look, so the phone is believed. The most that was seen stays.
  if (SEASON in passes) passes[SEASON] = Math.max(passes[SEASON], claims?.points ?? 0);
  // The phone only knows how many it has used. An old answer never gives them back.
  return { bought, spent: Math.min(bought, Math.max(account?.spent ?? 0, claims?.spent ?? 0)), passes };
};
/** Whether writing down what the phone says would change nothing. */
export const isSame = (a, b) =>
  (a.spent ?? 0) === b.spent && Object.keys(b.passes).every(pass => a.passes?.[pass] === b.passes[pass]);

const claimsOf = body => ({ spent: count(body.spent, 'spent'), points: count(body.points, 'points') });
const count = (value, name) => {
  if (value === undefined) return 0;
  if (!Number.isInteger(value) || value < 0 || value > MOST) throw new Refusal(400, name);
  return value;
};
const describe = (owner, { bought, spent, passes }) => ({ owner, bought, spent, passes });
