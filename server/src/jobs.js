/** The queue has this long for its own tries. What is older is for the sweep. */
const QUEUE_HOURS = 2;
/** A player is waiting for the answer. If the queue does not say anything, the sweep will do that work. */
const PATIENCE = 3000;

/**
 * What the server does when nobody is waiting. A job that fails is tried again later, so each one can be done
 * twice without harm.
 */
export function createJobs({ play, store, now = Date.now }) {
  /** Tells Google Play that the purchase has been given. Without this Google returns the money in three days. */
  async function finish({ key, token, products }) {
    await Promise.all(products.map(product => play.consume(product, token)));
    await store.finished(key);
  }
  return {
    finish,
    /** Goes over the payments that the queue could not finish, or that never got to it. @returns how many are still left. */
    async sweep() {
      let left = 0;
      for await (const some of store.unfinished(now() - QUEUE_HOURS * 3_600_000)) {
        const ends = await Promise.allSettled(some.map(finish));
        left += ends.filter(end => end.status === 'rejected').length;
      }
      return left;
    }
  };
}

/** Cloud Tasks: each job has its own queue, with its own retries. */
export function createQueue(functions, region, patience = PATIENCE) {
  const queues = new Map();
  return {
    async add(job, data) {
      if (!queues.has(job)) queues.set(job, functions.taskQueue(`locations/${region}/functions/${job}`));
      let timer;
      const late = new Promise((_, failed) => { timer = setTimeout(() => failed(Object.assign(new Error('the queue does not answer'), { code: 'late' })), patience); });
      await Promise.race([queues.get(job).enqueue(data, { dispatchDeadlineSeconds: 60 }), late]).finally(() => clearTimeout(timer));
    }
  };
}
