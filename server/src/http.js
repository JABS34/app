import { Refusal } from './tickets.js';
import { timed } from './traces.js';

const MOST_BYTES = 8192;

/**
 * The door of the server. The app is the only one that calls it, so no page of another site is let in:
 * there are no cookies and no CORS headers. The answers are so short that compressing them would make them longer.
 */
export const createHandler = answer => async (request, response) => {
  const reply = (status, body) => {
    response.statusCode = status;
    response.setHeader('Content-Type', 'application/json; charset=utf-8');
    response.setHeader('Cache-Control', 'no-store');
    response.setHeader('X-Content-Type-Options', 'nosniff');
    response.end(JSON.stringify(body));
  };
  try {
    if (request.method !== 'POST') throw new Refusal(405, 'method');
    if (!/^application\/json\b/i.test(request.headers['content-type'] ?? '')) throw new Refusal(415, 'json');
    const idToken = /^Bearer ([\w.-]+)$/.exec(request.headers.authorization ?? '')?.[1];
    reply(200, await timed('request', async () => answer({ idToken, from: connectionOf(request), body: parse(await read(request)) })));
  } catch (error) {
    if (error instanceof Refusal) return reply(error.status, { error: error.code });
    // The addresses of Google carry the purchase inside, and that does not get into the log.
    console.error('berneox', error.name, error.code ?? '', String(error.message).replace(/https?:\/\/\S+/g, '(address)').slice(0, 200));
    reply(503, { error: 'unavailable' });
  }
};

/** Google adds the address that really calls at the end. Whatever comes before it has been written by whoever calls. */
const connectionOf = request => String(request.headers['x-forwarded-for'] ?? '').split(',').at(-1).trim() || request.socket?.remoteAddress || '';

/** Firebase has read the body already; a plain server of Node has not. */
async function read(request) {
  if (request.rawBody) {
    if (request.rawBody.length > MOST_BYTES) throw new Refusal(413, 'size');
    return request.rawBody.toString('utf8');
  }
  const parts = [];
  let size = 0;
  for await (const part of request) {
    size += part.length;
    if (size > MOST_BYTES) throw new Refusal(413, 'size');
    parts.push(part);
  }
  return Buffer.concat(parts).toString('utf8');
}

function parse(text) {
  try {
    const body = JSON.parse(text);
    if (body && typeof body === 'object' && !Array.isArray(body)) return body;
  } catch { /* answered below */ }
  throw new Refusal(400, 'json');
}
