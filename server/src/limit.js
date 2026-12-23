const MINUTE = 60_000;

/**
 * How many times each account calls in a minute. It is counted in the memory of each instance and not in the
 * data base: it is there to stop who abuses, and stopping somebody must not cost a write for everybody else.
 */
export function createLimit(most, now = Date.now) {
  let minute, calls;
  return key => {
    const current = Math.floor(now() / MINUTE);
    if (current !== minute) [minute, calls] = [current, new Map()];
    const count = (calls.get(key) ?? 0) + 1;
    calls.set(key, count);
    return count <= most;
  };
}
