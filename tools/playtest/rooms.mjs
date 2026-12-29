// The rooms of server/src on this machine, for the session "retos". It says its address and lives until its input closes.
// The time is the one of the session: each call brings it.
import { pretendDuels } from '../../server/test/pretend.js';

const START = Date.UTC(2026, 0, 1);
let now = START;
const { server, address } = await pretendDuels({ now: () => now });
server.prependListener('request', request => { now = Math.max(now, START + (Number(request.headers['x-session-time']) || 0)); });
console.log(address);
process.stdin.resume().on('end', () => process.exit(0));
