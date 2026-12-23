import { FieldPath, FieldValue } from 'firebase-admin/firestore';
import { Refusal, isSame, settled } from './tickets.js';

/** What fits in one write of Firestore, with room to spare. */
const PAGE = 300;
const NOT_FOUND = 5, ALREADY_EXISTS = 6;

/** The accounts, in Firestore. The phone never touches this data base: its rules let nobody in. */
export function createStore(db, now = Date.now, page = PAGE) {
  const account = owner => db.collection('accounts').doc(owner);
  const purchase = key => db.collection('purchases').doc(key);

  /** What the phone says about an account is noted down, and what the account has is told. */
  async function settle(owner, claims) {
    const seen = (await account(owner).get()).data(), next = settled(seen, claims);
    // Nearly always there is nothing to write. And whoever has never bought anything leaves no trace.
    if (!seen || isSame(seen, next)) return next;
    // The data base keeps the largest one by itself, so nobody has to lock the account.
    const larger = { spent: FieldValue.maximum(next.spent) };
    for (const pass in next.passes) larger['passes.' + pass] = FieldValue.maximum(next.passes[pass]);
    await account(owner).update(larger).catch(error => {
      // Deleted meanwhile, and it must not come back.
      if (error.code !== NOT_FOUND) throw error;
    });
    return next;
  }

  return {
    settle,

    /**
     * The payment and what it gives are written together or not at all, and a payment can only be written once.
     * Nothing is read before: many calls at the same time do not wait for each other, and none is added twice.
     */
    async credit(owner, key, { tickets, passes, claims, order, product, test }) {
      const changes = db.batch();
      changes.create(purchase(key), { owner, tickets, order, product, test, at: new Date(now()) });
      const more = { bought: FieldValue.increment(tickets) };
      // An empty list here would wipe out the passes that the account already has.
      if (passes.length) more.passes = Object.fromEntries(passes.map(pass => [pass, FieldValue.increment(0)]));
      changes.set(account(owner), more, { merge: true });
      try {
        await changes.commit();
      } catch (error) {
        if (error.code !== ALREADY_EXISTS) throw error;
        if ((await purchase(key).get()).get('owner') !== owner) throw new Refusal(409, 'other-account');
      }
      return settle(owner, claims);
    },

    forget: owner => account(owner).delete(),

    /**
     * The payments stay without an owner: they are needed to not add them twice, and they name nobody.
     * It goes by pages, however many there are, and leaves alone what was bought after the account was deleted.
     */
    async erase(owner, before) {
      const mine = db.collection('purchases').where('owner', '==', owner).orderBy(FieldPath.documentId()).select('at').limit(page);
      for (let last = null; ;) {
        const found = await (last ? mine.startAfter(last) : mine).get();
        const old = found.docs.filter(each => each.get('at').toMillis() <= before);
        if (old.length) {
          const changes = db.batch();
          for (const each of old) changes.update(each.ref, { owner: null });
          await changes.commit();
        }
        if (found.size < page) return;
        last = found.docs.at(-1);
      }
    }
  };
}
