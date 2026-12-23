import { initializeApp } from 'firebase-admin/app';
import { getFirestore } from 'firebase-admin/firestore';
import { defineString } from 'firebase-functions/params';
import { onRequest } from 'firebase-functions/v2/https';
import { createIdentity, createPlay } from './google.js';
import { createHandler } from './http.js';
import { createStore } from './store.js';
import { createTickets } from './tickets.js';

const clientId = defineString('GOOGLE_WEB_CLIENT_ID', { description: 'The same web client id that the app has in google.json' });
const PACKAGE = 'com.berneox.app';

initializeApp();
let handler;

/** The only address of the server. A few instances are enough and keep the bill small if somebody abuses it. */
export const tickets = onRequest({ region: 'europe-west1', maxInstances: 5, memory: '256MiB', timeoutSeconds: 30, cors: false, invoker: 'public' }, (request, response) => {
  handler ??= createHandler(createTickets({ identity: createIdentity(clientId.value()), play: createPlay(PACKAGE), store: createStore(getFirestore()) }));
  return handler(request, response);
});
