import { randomBytes } from 'node:crypto';
import { FieldPath, FieldValue } from 'firebase-admin/firestore';
import { Refusal, isSame, settled } from './tickets.js';

const NOT_FOUND = 5, ALREADY_EXISTS = 6;
/** Two calls of the same account can cross. Each time one of them wins, so this is more than enough. */
const TRIES = 10;

/**
 * The accounts, in Firestore. The phone never touches this data base: its rules let nobody in.
 *
 *   accounts/{owner}    id, bought, passes, and what the phones have said: said.{id}.spent, said.{id}.pase_1
 *   purchases/{digest}  account (the id of above), what it gave, and what is left to tell Google: unfinished, left
 *
 * A payment only knows the id of its account. When the account is deleted nothing says any more whose it was.
 */
export function createStore(db, now = Date.now, page = 20) {
  const account = owner => db.collection('accounts').doc(owner);
  const purchase = key => db.collection('purchases').doc(key);
  /** Deleted meanwhile, and it must not come back. */
  const unlessGone = error => { if (error.code !== NOT_FOUND) throw error; };

  return {
    /** What the phone says about an account is noted down, and what the account has is told. */
    async settle(owner, claims) {
      const seen = (await account(owner).get()).data(), next = settled(owner, seen, claims);
      // Nearly always there is nothing to write. And whoever has never bought anything leaves no trace.
      if (!seen || isSame(seen, next)) return next;
      // The data base keeps the largest one by itself, so nobody has to lock the account. It is written under the id
      // that was read: if the account is another one by then, it does not count.
      const larger = {};
      for (const [name, value] of Object.entries({ spent: next.spent, ...next.passes })) larger[`said.${seen.id}.${name}`] = FieldValue.maximum(value);
      await account(owner).update(larger).catch(unlessGone);
      return next;
    },

    /**
     * The payment and what it gives are written together or not at all, and a payment can only be written once.
     * Nobody waits for anybody: whoever finds that another call has been faster looks again.
     *
     * @returns false when it is a pass that the account already has from another payment. It is neither given nor
     *          finished, so that Google returns the money.
     */
    async credit(owner, key, { tickets, passes, left, order, product, test }) {
      for (let i = 0; i < TRIES; i++) {
        const [mine, paid] = await db.getAll(account(owner), purchase(key), { fieldMask: ['id', 'passes', 'account'] });
        if (paid.exists) {
          if (!mine.exists || paid.get('account') !== mine.get('id')) throw new Refusal(409, 'other-account');
          return true;
        }
        if (!tickets && passes.every(pass => mine.get('passes')?.includes(pass))) return false;
        const id = mine.get('id') ?? randomBytes(12).toString('hex'), changes = db.batch();
        changes.create(purchase(key), { account: id, tickets, order, product, test, at: new Date(now()), ...(left.products.length ? { unfinished: true, left } : {}) });
        if (mine.exists) changes.update(account(owner), { bought: FieldValue.increment(tickets), ...(passes.length ? { passes: FieldValue.arrayUnion(...passes) } : {}) });
        else changes.create(account(owner), { id, bought: tickets, passes });
        try {
          await changes.commit();
          return true;
        } catch (error) {
          if (error.code !== ALREADY_EXISTS && error.code !== NOT_FOUND) throw error;
        }
      }
      throw new Error('the account is too busy');
    },

    /** Google already knows that this payment was given. */
    finished: key => purchase(key).update({ unfinished: FieldValue.delete(), left: FieldValue.delete() }).catch(unlessGone),

    /** Those that Google does not know about, by pages, however many there are. */
    async *unfinished(before) {
      const some = db.collection('purchases').where('unfinished', '==', true).orderBy(FieldPath.documentId()).select('at', 'left').limit(page);
      for (let last = null; ;) {
        const found = await (last ? some.startAfter(last) : some).get();
        yield found.docs.filter(each => each.get('at').toMillis() <= before).map(each => ({ key: each.id, ...each.get('left') }));
        if (found.size < page) return;
        last = found.docs.at(-1);
      }
    },

    forget: owner => account(owner).delete()
  };
}
