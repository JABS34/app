// The rooms of server/supabase on this machine, for the sessions "retos" and "linea". It says its address and lives until its input closes.
// The time is the one of the session: each call brings it.
import { serveRooms } from '../../server/test/rooms.js';

const START = Date.UTC(2026, 0, 1);
let now = START;
const { server, address } = await serveRooms({ now: () => now });
server.prependListener('request', request => { now = Math.max(now, START + (Number(request.headers['x-session-time']) || 0)); });
console.log(address);
process.stdin.resume().on('end', () => process.exit(0));
