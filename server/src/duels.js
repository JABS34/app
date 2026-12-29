import { randomInt } from 'node:crypto';
import { Refusal } from './tickets.js';

/** The letters of the codes: none of them is mistaken for another and they never make a word. The same ones as ChallengeCode in the app. */
export const LETTERS = '23456789BCDFGHJKMNPQRSTVWXYZ';
const CODE = new RegExp(`^[${LETTERS}]{6}$`), KEY = /^[0-9a-f]{32}$/;
/** What the app can send of each thing. The same limits as Challenge in the app. */
const GAMES = 4, MOST = { variant: 255, seed: 65535, edition: 15, step: 1_000_000, mark: 131_071 };

const SECOND = 1000;
/** A room that nobody touches in this long no longer exists. */
export const LIFE = 30 * 60 * SECOND;
/** Both have opened the game: this is what is left to count down. */
const COUNT = 4 * SECOND;
/** Somebody with nothing new still says from time to time that they are there. */
const BEAT = 10 * SECOND;
/** Silence after which the other one is told that nobody is there. */
const SILENCE = 30 * SECOND;
const TRIES = 5;

/** Calls in a minute from one connection. A whole class behind the same one still fits; somebody who tries codes does not. */
export const LIMITS = { open: 12, join: 24, tell: 1200, leave: 60 };

const code = () => Array.from({ length: 6 }, () => LETTERS[randomInt(LETTERS.length)]).join('');
const number = (body, name) => {
  const value = body[name];
  if (!Number.isInteger(value) || value < 0 || value > MOST[name]) throw new Refusal(400, name);
  return value;
};
const seat = (key, now) => ({ key, ready: false, step: 0, mark: 0, done: false, gone: false, at: now });

/**
 * The rooms where two people play the same game at the same time. Each phone plays its own; the room only carries how far
 * the other one is. There are no names, no accounts, no messages and no strangers: whoever comes in has been given the code.
 * Nothing is won here, so what a phone says is believed.
 *
 * @param rooms keeps the rooms: open(code, room) and change(code, change)
 * @param allow (what, from) => whether this connection can still call in this minute
 */
export function createDuels({ rooms, allow, now = Date.now, draw = code }) {
  /** Changes the room if it is still there and this player sits in it. */
  const enter = async (body, change) => {
    if (typeof body.room !== 'string' || !CODE.test(body.room)) throw new Refusal(404, 'room');
    if (typeof body.key !== 'string' || !KEY.test(body.key)) throw new Refusal(400, 'key');
    const at = now();
    const room = await rooms.change(body.room, seen => {
      if (!seen || seen.expires <= at) throw new Refusal(404, 'room');
      return change(seen, seen.players.findIndex(player => player.key === body.key), at);
    });
    return describe(body.room, room, room.players.findIndex(player => player.key === body.key), at);
  };

  const actions = {
    async open(body) {
      if (typeof body.key !== 'string' || !KEY.test(body.key)) throw new Refusal(400, 'key');
      if (!Number.isInteger(body.game) || body.game < 0 || body.game >= GAMES) throw new Refusal(400, 'game');
      const at = now();
      const room = { game: body.game, variant: number(body, 'variant'), seed: number(body, 'seed'), edition: number(body, 'edition'), starts: 0, expires: at + LIFE, players: [seat(body.key, at)] };
      for (let i = 0; i < TRIES; i++) {
        const name = draw();
        if (await rooms.open(name, room)) return describe(name, room, 0, at);
      }
      throw new Error('every code was taken');
    },

    /** The phone says which contents it has of each game, so that nobody sits down to answer different questions. */
    join: body => enter(body, (room, mine, at) => {
      // The answer got lost on the way and the phone asks again.
      if (mine >= 0) return room;
      const host = room.players[0];
      if (host.gone || at - host.at > SILENCE) throw new Refusal(404, 'room');
      if (room.players.length > 1) throw new Refusal(409, 'full');
      if (!Array.isArray(body.editions) || body.editions[room.game] !== room.edition) throw new Refusal(409, 'version');
      return { ...room, expires: at + LIFE, players: [host, seat(body.key, at)] };
    }),

    /** What this player has done so far. The answer is what the other one has done. */
    tell: body => {
      const step = number(body, 'step'), mark = number(body, 'mark');
      return enter(body, (room, mine, at) => {
        if (mine < 0) throw new Refusal(404, 'room');
        const seen = room.players[mine];
        // What was finished does not change any more.
        const next = seen.done ? { ...seen, gone: false } : { ...seen, ready: seen.ready || body.ready === true, step, mark, done: body.done === true, gone: false };
        const news = ['ready', 'step', 'mark', 'done', 'gone'].some(name => next[name] !== seen[name]);
        const players = room.players.map((player, i) => i === mine ? { ...next, at } : player);
        const starts = room.starts || (players.length > 1 && players.every(player => player.ready) ? at + COUNT : 0);
        // Most calls bring nothing new, and then nothing is written.
        return news || starts !== room.starts || at - seen.at >= BEAT ? { ...room, starts, expires: at + LIFE, players } : room;
      });
    },

    leave: body => enter(body, (room, mine) => {
      if (mine < 0) throw new Refusal(404, 'room');
      return room.players[mine].gone ? room : { ...room, players: room.players.map((player, i) => i === mine ? { ...player, gone: true } : player) };
    })
  };

  return async ({ from, body }) => {
    const action = Object.hasOwn(actions, body.action) ? actions[body.action] : null;
    if (!action) throw new Refusal(400, 'action');
    if (!allow(body.action, from)) throw new Refusal(429, 'slow-down');
    return action(body);
  };
}

/** What a player may know: the game, and how the other one is doing. Never the key of anybody. */
function describe(name, room, mine, now) {
  const other = room.players[1 - mine];
  return {
    room: name, game: room.game, variant: room.variant, seed: room.seed, edition: room.edition,
    startsIn: room.starts ? Math.max(0, room.starts - now) : -1, joined: Boolean(other),
    step: other?.step ?? 0, mark: other?.mark ?? 0, done: other?.done ?? false,
    gone: Boolean(other) && !other.done && (other.gone || now - other.at > SILENCE)
  };
}
