import { initializeApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';
import { getFunctions } from 'firebase-admin/functions';
import { setGlobalOptions } from 'firebase-functions/v2';
import { defineString } from 'firebase-functions/params';
import { onRequest } from 'firebase-functions/v2/https';
import { onTaskDispatched } from 'firebase-functions/v2/tasks';
import { createIdentity, createPlay } from './google.js';
import { createHandler } from './http.js';
import { createJobs, createQueue } from './jobs.js';
import { createLimit } from './limit.js';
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

/** The only address of the server. Google starts more instances when many call at once, up to a number that keeps the bill small if somebody abuses it. */
let handler;
export const tickets = onRequest({ concurrency: 80, maxInstances: 20, cors: false, invoker: 'public' }, (request, response) => {
  handler ??= createHandler(createTickets({
    ...parts(), identity: createIdentity(clientId.value()), queue: createQueue(getFunctions(), REGION), allow: createLimit(MOST_CALLS)
  }));
  return handler(request, response);
});

/** Tries for almost two days, more and more apart. Google waits for three before it returns the money. */
const patient = { retryConfig: { maxAttempts: 15, minBackoffSeconds: 60, maxBackoffSeconds: 21_600, maxDoublings: 9 }, rateLimits: { maxConcurrentDispatches: 10, maxDispatchesPerSecond: 10 }, maxInstances: 3 };
const job = name => onTaskDispatched(patient, request => timed(name, () => createJobs(parts())[name](request.data)));
export const finish = job('finish');
export const erase = job('erase');
