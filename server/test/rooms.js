import { randomBytes } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { createServer } from 'node:http';

const MIGRATION = new URL('../supabase/migrations/20261230120000_rooms.sql', import.meta.url);
/** What Supabase has already done before the first migration. */
const BEFORE = `
  do $$ begin create role anon nologin; exception when duplicate_object then null; end $$;
  grant usage on schema public to anon;`;
/** Here the hour is the one that each test says. In the one that players use there is no way to say it. */
const CLOCK = `create or replace function berneox.clock() returns timestamptz language sql volatile set search_path = '' as
  $$ select coalesce(to_timestamp(nullif(current_setting('test.now', true), '')::double precision / 1000), clock_timestamp()) $$;`;

/**
 * The rooms on this machine: a Postgres that lives inside this program or, with DATABASE_URL, a real one, where two calls
 * can arrive at once. It never touches a data base that is somewhere else.
 */
export async function openRooms({ now, connections = 10 } = {}) {
  const url = process.env.DATABASE_URL && new URL(process.env.DATABASE_URL);
  const base = url ? await openReal(url, connections) : await openInside();
  await base.exec(BEFORE + await readFile(MIGRATION, 'utf8') + (now ? CLOCK : ''));

  /** The same that PostgREST does with a call: whose it is, the function with the whole body, and the number it answers with. */
  const call = (body, headers = {}) => base.step(async query => {
    await query("select set_config('request.headers', $1, true), set_config('test.now', $2, true), set_config('role', 'anon', true)", [JSON.stringify(headers), now ? String(now()) : '']);
    const { rows: [{ answer }] } = await query('select public.duels($1::jsonb) as answer', [body]);
    const { rows: [{ status }] } = await query("select current_setting('response.status', true) as status");
    return { status: Number(status) || 200, body: answer };
  });
  return { call, look: base.look, close: base.close, isReal: Boolean(url) };
}

async function openInside() {
  const { PGlite } = await import('@electric-sql/pglite');
  const db = new PGlite();
  return {
    exec: text => db.exec(text),
    step: work => db.transaction(step => work((text, values) => step.query(text, values))),
    look: async (text, values) => (await db.query(text, values)).rows,
    close: () => db.close()
  };
}

async function openReal(url, connections) {
  if (!['localhost', '127.0.0.1', ''].includes(url.hostname)) throw new Error('DATABASE_URL has to be on this machine');
  const { default: { Client, Pool } } = await import('pg');
  const name = 'berneox_test_' + randomBytes(6).toString('hex'), door = new Client({ connectionString: url.href });
  await door.connect();
  await door.query(`create database ${name}`);
  const pool = new Pool({ connectionString: Object.assign(new URL(url), { pathname: '/' + name }).href, max: connections });
  return {
    exec: text => pool.query(text),
    async step(work) {
      const client = await pool.connect();
      try {
        await client.query('begin');
        const end = await work((text, values) => client.query(text, values));
        await client.query('commit');
        return end;
      } catch (error) {
        await client.query('rollback');
        throw error;
      } finally {
        client.release();
      }
    },
    look: async (text, values) => (await pool.query(text, values)).rows,
    async close() {
      await pool.end();
      await door.query(`drop database ${name}`);
      await door.end();
    }
  };
}

/** The door of the rooms, as Supabase shows it to the app. The rehearsals of the app play against it (tools/playtest). */
export async function serveRooms(options) {
  const rooms = await openRooms(options);
  const server = createServer(async (request, response) => {
    const reply = (status, body) => {
      response.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' });
      response.end(JSON.stringify(body));
    };
    try {
      const parts = [];
      for await (const part of request) parts.push(part);
      const { status, body } = await rooms.call(Buffer.concat(parts).toString('utf8'), request.headers);
      reply(status, body);
    } catch (error) {
      console.error('rooms', error.message);
      reply(500, { message: error.message });
    }
  });
  await new Promise(ready => server.listen(options?.port ?? 0, '127.0.0.1', ready));
  return {
    server, rooms, address: `http://127.0.0.1:${server.address().port}/`,
    async close() {
      await new Promise(done => server.close(done));
      await rooms.close();
    }
  };
}
