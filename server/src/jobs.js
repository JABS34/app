/**
 * What the queue does when nobody is waiting. A job that fails is tried again later, so each one can be done
 * twice without harm.
 */
export const createJobs = ({ play, store }) => ({
  /** Tells Google Play that the purchase has been given. Without this Google returns the money in three days. */
  finish: ({ product, token }) => play.consume(product, token),
  /** The payments of a deleted account stay, so that nobody can use them again, but they name nobody. */
  erase: ({ owner, before }) => store.erase(owner, before)
});

/** Cloud Tasks: each job has its own queue, with its own retries. */
export function createQueue(functions, region) {
  const queues = new Map();
  return {
    add(job, data) {
      if (!queues.has(job)) queues.set(job, functions.taskQueue(`locations/${region}/functions/${job}`));
      return queues.get(job).enqueue(data, { dispatchDeadlineSeconds: 60 });
    }
  };
}
