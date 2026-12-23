import { Refusal, credited, settled } from './tickets.js';

const MINUTE = 60_000;

/**
 * The accounts, in Firestore. Each change is one transaction, so two calls at the same time cannot add the
 * same purchase twice. The phone never touches this data base: its rules let nobody in.
 */
export function createStore(db, now = Date.now) {
  const account = owner => db.collection('accounts').doc(owner);
  const purchase = key => db.collection('purchases').doc(key);
  const calls = owner => db.collection('calls').doc(owner);
  return {
    allow: (owner, most) => db.runTransaction(async change => {
      const minute = Math.floor(now() / MINUTE);
      const seen = (await change.get(calls(owner))).data();
      const count = seen?.minute === minute ? seen.count + 1 : 1;
      if (count > most) return false;
      change.set(calls(owner), { minute, count, until: new Date(now() + 60 * MINUTE) });
      return true;
    }),

    settle: (owner, spent) => db.runTransaction(async change => {
      const saved = (await change.get(account(owner))).data();
      const next = settled(saved, spent);
      // Whoever has never bought anything leaves no trace.
      if (saved && next.spent !== saved.spent) change.set(account(owner), next);
      return next;
    }),

    credit: (owner, key, { tickets, spent, order, product, test }) => db.runTransaction(async change => {
      const [before, saved] = (await change.getAll(purchase(key), account(owner))).map(each => each.data());
      if (before && before.owner !== owner) throw new Refusal(409, 'other-account');
      const next = before ? settled(saved, spent) : credited(saved, tickets, spent);
      change.set(account(owner), next);
      if (!before) change.set(purchase(key), { owner, tickets, order, product, test, at: new Date(now()) });
      return next;
    }),

    /** The purchases stay without an owner: they are needed to not add them twice, and they name nobody. */
    forget: async owner => {
      const mine = await db.collection('purchases').where('owner', '==', owner).get();
      const changes = db.batch();
      mine.forEach(each => changes.update(each.ref, { owner: null }));
      changes.delete(account(owner));
      changes.delete(calls(owner));
      await changes.commit();
    }
  };
}
