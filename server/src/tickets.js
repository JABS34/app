import { createHash } from 'node:crypto';

/** What each product of Google Play gives. The app shows the same amounts, but only these ones count. */
export const PACKS = Object.freeze({ billetes_5: 5, billetes_15: 15, billetes_40: 40 });
/** Calls of one account in a minute. Somebody who plays does not get near it. */
export const MOST_CALLS = 30;
const MOST_TICKETS = 100_000;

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
 * @param play     asks Google Play: purchase(token) and consume(product, token)
 * @param store    keeps the accounts: allow, settle, credit and forget
 */
export function createTickets({ identity, play, store }) {
  return async ({ idToken, body }) => {
    const subject = idToken ? await identity(idToken) : null;
    if (!subject) throw new Refusal(401, 'account');
    const owner = ownerOf(subject);
    if (!await store.allow(owner, MOST_CALLS)) throw new Refusal(429, 'slow-down');
    switch (body.action) {
      case 'balance': return describe(owner, await store.settle(owner, count(body.spent)));
      case 'buy': return describe(owner, await buy(owner, body));
      case 'forget':
        await store.forget(owner);
        return describe(owner, { bought: 0, spent: 0 });
      default: throw new Refusal(400, 'action');
    }
  };

  async function buy(owner, body) {
    const token = body.purchase;
    if (typeof token !== 'string' || !/^[\w.-]{16,2000}$/.test(token)) throw new Refusal(400, 'purchase');
    const spent = count(body.spent);
    // Nothing that the phone says about the purchase is believed: product, state and account come from Google.
    const purchase = await play.purchase(token);
    if (!purchase) throw new Refusal(404, 'unknown-purchase');
    const state = purchase.purchaseStateContext?.purchaseState;
    if (state === 'PENDING') throw new Refusal(402, 'pending');
    if (state !== 'PURCHASED') throw new Refusal(410, 'not-paid');
    if (purchase.obfuscatedExternalAccountId !== owner) throw new Refusal(409, 'other-account');
    const items = purchase.productLineItem ?? [];
    let tickets = 0;
    for (const item of items) {
      const each = Object.hasOwn(PACKS, item.productId) ? PACKS[item.productId] : 0;
      if (!each) throw new Refusal(422, 'unknown-product');
      const details = item.productOfferDetails ?? {};
      // Given back in part or whole before it got here: only what is still paid counts.
      tickets += each * (details.refundableQuantity ?? details.quantity ?? 1);
    }
    if (!tickets) throw new Refusal(410, 'not-paid');

    const account = await store.credit(owner, digest(token), {
      tickets, spent, order: purchase.orderId ?? null, product: items[0].productId, test: Boolean(purchase.testPurchaseContext)
    });
    // Google lets it be bought again once it is consumed. If this fails, the phone sends the purchase again
    // the next time and nothing is added twice.
    for (const item of items)
      if (item.productOfferDetails?.consumptionState !== 'CONSUMPTION_STATE_CONSUMED') await play.consume(item.productId, token);
    return account;
  }
}

/** How an account changes. Every store uses these, inside its own transaction. */
export const settled = (account, spent) => {
  const bought = Math.min(MOST_TICKETS, account?.bought ?? 0);
  // The phone only knows how many it has used. An old answer never gives them back.
  return { bought, spent: Math.min(bought, Math.max(account?.spent ?? 0, spent)) };
};
export const credited = (account, tickets, spent) => {
  const before = settled(account, spent);
  return { bought: Math.min(MOST_TICKETS, before.bought + tickets), spent: before.spent };
};

const count = value => {
  if (value === undefined) return 0;
  if (!Number.isInteger(value) || value < 0 || value > MOST_TICKETS) throw new Refusal(400, 'spent');
  return value;
};
const describe = (owner, { bought, spent }) => ({ owner, bought, spent });
