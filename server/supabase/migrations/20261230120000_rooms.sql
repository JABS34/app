-- The rooms where two people play the same game at the same time, in the Supabase of BERNEOX. The app only calls
-- public.duels: everything else is in a schema that nobody can see from outside. There are no names, no accounts, no
-- messages and no strangers: whoever comes in has been given the code. Nothing is won here, so what a phone says is believed.
--
-- Two kinds of games fit in a room. When each one plays their own (the forest, Piano, Memory, the five checkmates), it carries
-- how far the other one is. In a game of chess it also keeps what both have said, one after the other: the moves. Both phones
-- read the same list from the beginning, so both have the same board.

create schema berneox;
revoke all on schema berneox from public;

-- They are not worth keeping through a power cut, and without that writing them costs very little.
create unlogged table berneox.rooms (
  code text primary key check (code ~ '^[2-9BCDFGHJKMNPQRSTVWXYZ]{6}$'),
  game smallint not null,
  variant smallint not null,
  seed integer not null,
  edition smallint not null,
  -- When both have the game open.
  starts timestamptz,
  expires timestamptz not null,
  -- What has been said in it. The first sign is the seat of whoever said it: «0e2e4», «1resign».
  said text[] not null default '{}'
);
create index rooms_by_end on berneox.rooms (expires);

create unlogged table berneox.seats (
  code text not null references berneox.rooms on delete cascade,
  place smallint not null check (place in (0, 1)),
  -- A number that only that phone knows, new in each room.
  key text not null,
  ready boolean not null default false,
  step integer not null default 0,
  mark integer not null default 0,
  done boolean not null default false,
  gone boolean not null default false,
  heard_at timestamptz not null,
  primary key (code, place)
);

-- How many times each connection has called in this minute. The connection is not written as it is.
create unlogged table berneox.calls (
  minute timestamptz not null,
  what text not null,
  connection text not null,
  count integer not null,
  primary key (minute, what, connection)
);
create table berneox.salt (only_one boolean primary key default true check (only_one), value text not null);
insert into berneox.salt (value) values (gen_random_uuid()::text);

-- Nobody has any rule to go through, so not even a mistake in the schema would show them.
alter table berneox.rooms enable row level security;
alter table berneox.seats enable row level security;
alter table berneox.calls enable row level security;
alter table berneox.salt enable row level security;

create function berneox.clock() returns timestamptz language sql volatile set search_path = '' as $$ select clock_timestamp() $$;

-- Ends the call with one of the words that the app understands.
create function berneox.refuse(why text) returns void language plpgsql set search_path = '' as $$
begin
  raise exception using errcode = 'BX001', message = why;
end $$;

-- A whole number of the call, from 0 to the most that the app can send. The same limits as Challenge in the app.
create function berneox.number(body jsonb, name text, most integer) returns integer language plpgsql immutable set search_path = '' as $$
declare
  value jsonb := body -> name;
begin
  if value is null or jsonb_typeof(value) <> 'number' or value::text !~ '^[0-9]{1,9}$' or value::text::integer > most then
    perform berneox.refuse(name);
  end if;
  return value::text::integer;
end $$;

-- Who calls, so that they can be counted and not known. A home with the new addresses has millions of them, and they count as one.
create function berneox.connection() returns text language plpgsql stable set search_path = '' as $$
declare
  headers json := coalesce(nullif(current_setting('request.headers', true), ''), '{}')::json;
  -- Cloudflare, that is in front of Supabase, writes the first one and nobody else can.
  address text := btrim(coalesce(headers ->> 'cf-connecting-ip', split_part(headers ->> 'x-forwarded-for', ',', 1), ''));
begin
  if pg_catalog.pg_input_is_valid(address, 'inet') and family(address::inet) = 6 then
    address := network(set_masklen(address::inet, 64))::text;
  end if;
  return left(encode(sha256(convert_to((select value from berneox.salt) || address, 'UTF8')), 'hex'), 32);
end $$;

-- Whether it can still call in this minute. A whole class behind one connection fits; somebody who tries codes does not.
create function berneox.allow(kind text, who text, most integer, at timestamptz) returns boolean language sql volatile set search_path = '' as $$
  insert into berneox.calls as seen (minute, what, connection, count) values (date_trunc('minute', at), kind, who, 1)
  on conflict (minute, what, connection) do update set count = seen.count + 1
  returning count <= most
$$;

-- What nobody uses any more.
create function berneox.clean() returns void language sql volatile set search_path = '' as $$
  delete from berneox.rooms where code in (select code from berneox.rooms where expires <= berneox.clock() order by expires limit 200 for update skip locked);
  delete from berneox.calls where minute < berneox.clock() - interval '2 minutes';
$$;

-- What a player may know: the game, how the other one is doing, and what they had not heard yet. Never the key of anybody.
create function berneox.describe(name text, mine smallint, heard integer, at timestamptz) returns jsonb language sql stable set search_path = '' as $$
  select jsonb_build_object(
    'room', room.code, 'game', room.game, 'variant', room.variant, 'seed', room.seed, 'edition', room.edition,
    'startsIn', case when room.starts is null then -1 else greatest(0, round(extract(epoch from room.starts - at) * 1000))::integer end,
    'joined', other.code is not null, 'step', coalesce(other.step, 0), 'mark', coalesce(other.mark, 0), 'done', coalesce(other.done, false),
    -- They have said goodbye, or nothing has been heard from them for a while.
    'left', coalesce(other.gone and not other.done, false),
    'gone', coalesce(not other.done and (other.gone or at - other.heard_at > interval '30 seconds'), false),
    'from', heard, 'said', to_jsonb(room.said[heard + 1:]))
  from berneox.rooms room left join berneox.seats other on other.code = room.code and other.place = 1 - mine
  where room.code = name
$$;

create function berneox.answer(body jsonb, action text, at timestamptz) returns jsonb language plpgsql volatile set search_path = '' as $$
declare
  letters constant text := '23456789BCDFGHJKMNPQRSTVWXYZ';
  -- A room that nobody touches in this long no longer exists.
  life constant interval := interval '30 minutes';
  -- Both have opened the game: this is what is left to count down.
  countdown constant interval := interval '4 seconds';
  -- Somebody with nothing new still says from time to time that they are there.
  beat constant interval := interval '10 seconds';
  -- Whoever opens a room goes to another app to send the code, and there this one sleeps. They are waited for this long.
  away constant interval := interval '10 minutes';
  most_said constant integer := 1200;
  my_key text := body ->> 'key';
  name text := body ->> 'room';
  word text := coalesce(body ->> 'say', '');
  room berneox.rooms;
  me berneox.seats;
  told berneox.seats;
  number bigint;
  heard integer := 0;
begin
  if jsonb_typeof(body -> 'key') is distinct from 'string' or my_key !~ '^[0-9a-f]{32}$' then perform berneox.refuse('key'); end if;

  if action = 'open' then
    room.game := berneox.number(body, 'game', 3);
    room.variant := berneox.number(body, 'variant', 255);
    room.seed := berneox.number(body, 'seed', 65535);
    room.edition := berneox.number(body, 'edition', 15);
    perform berneox.clean();
    for i in 1..5 loop
      -- A number that nobody can guess, written with the letters of the codes.
      number := ('x' || left(gen_random_uuid()::text, 8) || substr(gen_random_uuid()::text, 1, 4))::bit(48)::bigint;
      name := '';
      for j in 1..6 loop
        name := name || substr(letters, (number % 28)::integer + 1, 1);
        number := number / 28;
      end loop;
      insert into berneox.rooms (code, game, variant, seed, edition, expires) values (name, room.game, room.variant, room.seed, room.edition, at + life) on conflict do nothing;
      if found then
        insert into berneox.seats (code, place, key, heard_at) values (name, 0, my_key, at);
        return berneox.describe(name, 0::smallint, 0, at);
      end if;
    end loop;
    perform berneox.refuse('unavailable');
  end if;

  if jsonb_typeof(body -> 'room') is distinct from 'string' or name !~ '^[2-9BCDFGHJKMNPQRSTVWXYZ]{6}$' then perform berneox.refuse('room'); end if;

  if action = 'tell' then
    told.step := berneox.number(body, 'step', 1000000);
    told.mark := berneox.number(body, 'mark', 131071);
    -- The versions that only know how to race do not say these two.
    if body ? 'heard' then heard := berneox.number(body, 'heard', most_said); end if;
    if word <> '' and word !~ '^([a-h][1-8][a-h][1-8][qrbn]?|resign|draw|accept|decline|again)$' then perform berneox.refuse('say'); end if;
    select * into room from berneox.rooms where code = name and expires > at;
    if found then select * into me from berneox.seats where code = name and key = my_key; end if;
    if not found then perform berneox.refuse('room'); end if;
    if heard > cardinality(room.said) then perform berneox.refuse('heard'); end if;
    -- Most calls bring nothing new, and then nothing is written nor anybody waits for anybody.
    if at - me.heard_at < beat and not me.gone and word = '' and (me.done
      or (me.ready or body -> 'ready' is distinct from 'true') and me.step = told.step and me.mark = told.mark and body -> 'done' is distinct from 'true') then
      return berneox.describe(name, me.place, heard, at);
    end if;
  end if;

  -- From here on, two that change the room at once wait for each other.
  select * into room from berneox.rooms where code = name and expires > at for update;
  if not found then perform berneox.refuse('room'); end if;
  select * into me from berneox.seats where code = name and key = my_key;

  if action = 'join' then
    -- The answer got lost on the way and the phone asks again.
    if me.code is null then
      if not exists (select from berneox.seats where code = name and place = 0 and not gone and at - heard_at <= away) then perform berneox.refuse('room'); end if;
      if exists (select from berneox.seats where code = name and place = 1) then perform berneox.refuse('full'); end if;
      -- The phone says which contents it has of each game, so that nobody sits down to play something different.
      if jsonb_typeof(body -> 'editions') is distinct from 'array' or body -> 'editions' -> room.game::integer is distinct from to_jsonb(room.edition) then perform berneox.refuse('version'); end if;
      insert into berneox.seats (code, place, key, heard_at) values (name, 1, my_key, at) returning * into me;
      update berneox.rooms set expires = at + life where code = name;
    end if;
    return berneox.describe(name, me.place, 0, at);
  end if;

  if me.code is null then perform berneox.refuse('room'); end if;

  if action = 'leave' then
    if exists (select from berneox.seats where code = name and place <> me.place and not gone) then
      update berneox.seats set gone = true where code = name and place = me.place;
      return berneox.describe(name, me.place, 0, at);
    end if;
    -- Nobody is left inside.
    delete from berneox.rooms where code = name;
    return jsonb_build_object('room', name);
  end if;

  -- What was finished does not change any more.
  update berneox.seats set gone = false, heard_at = at,
    ready = me.ready or not me.done and body -> 'ready' is not distinct from 'true',
    step = case when me.done then me.step else told.step end,
    mark = case when me.done then me.mark else told.mark end,
    done = me.done or body -> 'done' is not distinct from 'true'
  where code = name and place = me.place;
  if room.starts is null and (select count(*) = 2 and bool_and(ready) from berneox.seats where code = name) then room.starts := at + countdown; end if;
  -- Only whoever has heard everything can add something. If not, they are first told what they did not know.
  if word <> '' and heard = cardinality(room.said) then
    if room.game <> 3 or room.variant <> 1 or room.starts is null then perform berneox.refuse('say'); end if;
    if heard >= most_said then perform berneox.refuse('long'); end if;
    room.said := room.said || (me.place || word);
  end if;
  update berneox.rooms set starts = room.starts, said = room.said, expires = at + life where code = name;
  return berneox.describe(name, me.place, heard, at);
end $$;

-- The only door. It answers with the game and how the other one is doing, or with {"error": …} and its number.
create function public.duels(jsonb) returns jsonb language plpgsql volatile security definer set search_path = '' as $$
declare
  body constant jsonb := $1;
  action constant text := body ->> 'action';
  at constant timestamptz := berneox.clock();
  most constant integer := case action when 'open' then 30 when 'join' then 60 when 'tell' then 6000 when 'leave' then 120 end;
  problem text;
begin
  if jsonb_typeof(body) is distinct from 'object' or pg_column_size(body) > 4000 then problem := 'json';
  elsif most is null or jsonb_typeof(body -> 'action') <> 'string' then problem := 'action';
  -- Whatever each one does, all together cannot fill the data base either.
  elsif not berneox.allow(action, berneox.connection(), most, at) or action = 'open' and not berneox.allow('open', 'everybody', 600, at) then problem := 'slow-down';
  else
    begin
      return berneox.answer(body, action, at);
    exception when sqlstate 'BX001' then problem := sqlerrm;
    end;
  end if;
  perform set_config('response.status', case problem when 'room' then '404' when 'full' then '409' when 'version' then '409' when 'long' then '409' when 'slow-down' then '429' when 'unavailable' then '503' else '400' end, true);
  return jsonb_build_object('error', problem);
end $$;

revoke all on all functions in schema berneox from public;
revoke all on function public.duels(jsonb) from public;
do $$
begin
  -- The three doors of Supabase. Only whoever comes with the public key of the app may call.
  if exists (select from pg_roles where rolname = 'authenticated') then revoke all on function public.duels(jsonb) from authenticated; end if;
  if exists (select from pg_roles where rolname = 'service_role') then revoke all on function public.duels(jsonb) from service_role; end if;
end $$;
grant execute on function public.duels(jsonb) to anon;
