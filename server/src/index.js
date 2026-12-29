import { initializeApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';
import { getFunctions } from 'firebase-admin/functions';
import { setGlobalOptions } from 'firebase-functions/v2';
import { defineString } from 'firebase-functions/params';
import { HttpsError, onRequest } from 'firebase-functions/v2/https';
import { onSchedule } from 'firebase-functions/v2/scheduler';
import { onTaskDispatched } from 'firebase-functions/v2/tasks';
import { LIMITS, createDuels } from './duels.js';
import { createIdentity, createPlay } from './google.js';
import { createHandler } from './http.js';
import { createJobs, createQueue } from './jobs.js';
import { createLimit } from './limit.js';
import { createRooms } from './rooms.js';
import { createStore } from './store.js';
import { MOST_CALLS, createTickets } from './tickets.js';
import { timed, watch } from './traces.js';

const clientId = defineString('GOOGLE_WEB_CLIENT_ID', { description: 'The same web client id that the app has in google.json' });
const PACKAGE = 'com.berneox.app';
/** The same one that firebase.json gives to the data base, so that they are next to each other. */
const REGION = 'europe-west1';

setGlobalOptions({ region: REGION, memory: '256MiB', cpu: 1, timeoutSeconds: 30 });
watch();
initializeApp();

// One of each for the whole instance: the connections with Firestore and Google are kept and shared.
let shared;
const parts = () => shared ??= { play: createPlay(PACKAGE), store: createStore(getFirestore()) };

/** The address of the purchases. Google starts more instances when many call at once, up to a number that keeps the bill small if somebody abuses it. */
let handler;
// The load test took it to 281 MB, and an instance that goes beyond its memory is shut down with everybody inside.
export const tickets = onRequest({ memory: '512MiB', concurrency: 80, maxInstances: 20, cors: false, invoker: 'public' }, (request, response) => {
  handler ??= createHandler(createTickets({
    ...parts(), identity: createIdentity(clientId.value()), queue: createQueue(getFunctions(), REGION), allow: createLimit(MOST_CALLS)
  }));
  return handler(request, response);
});

/** The rooms where two people play at the same time. It works without the one of the purchases, and has nothing to do with money. */
let room;
export const duels = onRequest({ memory: '512MiB', concurrency: 80, maxInstances: 10, cors: false, invoker: 'public' }, (request, response) => {
  if (!room) {
    const limits = Object.fromEntries(Object.entries(LIMITS).map(([what, most]) => [what, createLimit(most)]));
    room = createHandler(createDuels({ rooms: createRooms(getFirestore()), allow: (what, from) => limits[what](from) }));
  }
  return room(request, response);
});

/** Tries for about an hour, more and more apart. */
const patient = { retryConfig: { maxAttempts: 8, minBackoffSeconds: 30, maxBackoffSeconds: 3600, maxDoublings: 7 }, rateLimits: { maxConcurrentDispatches: 10, maxDispatchesPerSecond: 10 }, maxInstances: 3 };
export const finish = onTaskDispatched(patient, async request => {
  try {
    await timed('finish', () => createJobs(parts()).finish(request.data));
  } catch {
    // It is written down already, without the purchase. Failing is what makes the queue try again.
    throw new HttpsError('internal', 'finish');
  }
});

/** What the queue could not do. Google waits for three days before it returns the money, so there are a dozen chances more. */
export const sweep = onSchedule({ schedule: 'every 6 hours', maxInstances: 1, timeoutSeconds: 300 }, async () => {
  const left = await timed('sweep', () => createJobs(parts()).sweep());
  if (left) console.warn(JSON.stringify({ severity: 'WARNING', message: 'unfinished payments', left }));
});
