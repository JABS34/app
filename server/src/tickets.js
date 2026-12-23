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
    this.expected = true;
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
 * @param store    keeps the accounts: settle, credit, finished and forget
 * @param queue    leaves for later what nobody has to wait for: add(job, data)
 * @param allow    (owner) => whether this account can still call in this minute
 */
export function createTickets({ identity, play, store, queue, allow }) {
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
        await timed('forget', () => store.forget(owner));
        return describe(owner, settled(owner));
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

    // Google keeps the money for good, and lets the same thing be bought again, once it hears that it was given.
    // What is left to tell is written together with the payment, so that it is never forgotten.
    const left = { token, products: items.filter(item => item.productOfferDetails?.consumptionState !== 'CONSUMPTION_STATE_CONSUMED').map(item => item.productId) };
    const isGiven = await timed('credit', () => store.credit(owner, key, {
      ...gives, left, order: purchase.orderId ?? null, product: items[0].productId, test: Boolean(purchase.testPurchaseContext)
    }));
    // The player does not wait for that. If not even the queue answers, the sweep finds it later.
    if (isGiven && left.products.length) await queue.add('finish', { key, ...left }).catch(error => console.error('berneox', 'queue', error.code ?? error.name));
    return timed('settle', () => store.settle(owner, claims));
  }
}

/**
 * What an account has, with what the phone says about it.
 *
 * Each account has an id by chance, made with its first purchase. The phone keeps it and says it back with the
 * billetes that it has used, so that those of one player are never taken from another who uses the same phone,
 * nor from the account that somebody makes again after deleting the first one.
 */
export const settled = (owner, account, claims) => {
  const said = account?.said?.[account.id] ?? {}, bought = Math.min(MOST, account?.bought ?? 0);
  const used = account && claims?.account === account.id ? claims.spent : 0;
  return {
    account: account?.id ?? owner, bought,
    // The phone only knows how many it has used. An old answer never gives them back.
    spent: Math.min(bought, Math.max(said.spent ?? 0, used)),
    // The points only change how things look, so the phone is believed. The most that was seen stays.
    passes: Object.fromEntries((account?.passes ?? []).map(pass => [pass, Math.max(said[pass] ?? 0, pass === SEASON ? claims?.points ?? 0 : 0)]))
  };
};
/** Whether writing down what the phone says would change nothing. */
export const isSame = (account, next) => {
  const said = account.said?.[account.id] ?? {};
  return (said.spent ?? 0) === next.spent && Object.entries(next.passes).every(([pass, points]) => (said[pass] ?? 0) === points);
};

const claimsOf = body => ({ account: typeof body.account === 'string' ? body.account : '', spent: count(body.spent, 'spent'), points: count(body.points, 'points') });
/** Too much is not a reason to refuse a payment that is already made: it counts as the most. */
const count = (value, name) => {
  if (value === undefined) return 0;
  if (!Number.isInteger(value) || value < 0) throw new Refusal(400, name);
  return Math.min(MOST, value);
};
const describe = (owner, { account, bought, spent, passes }) => ({ owner, account, bought, spent, passes });
