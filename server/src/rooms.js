import { Timestamp } from 'firebase-admin/firestore';

const ALREADY_EXISTS = 6;

/**
 * The rooms, in Firestore: rooms/{code}. They hold nobody's name nor account, and Firestore deletes them by itself a while
 * after `expires` (the rule is in firestore.indexes.json).
 */
export function createRooms(db) {
  const place = code => db.collection('rooms').doc(code);
  const kept = room => ({ ...room, expires: Timestamp.fromMillis(room.expires) });

  return {
    /** @returns false when somebody has that code. */
    async open(code, room) {
      try {
        await place(code).create(kept(room));
        return true;
      } catch (error) {
        if (error.code === ALREADY_EXISTS) return false;
        throw error;
      }
    },

    /** Two that change the room at once wait for each other. What comes back the same is not written. */
    change: (code, change) => db.runTransaction(async step => {
      const seen = (await step.get(place(code))).data(), room = seen && { ...seen, expires: seen.expires.toMillis() };
      const next = change(room);
      if (next !== room) step.set(place(code), kept(next));
      return next;
    })
  };
}
