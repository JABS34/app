-- Opening a room already takes away the old ones. This does it as well when nobody opens any for a while, so that nothing
-- stays longer than what the privacy text says.
create extension if not exists pg_cron with schema pg_catalog;
select cron.schedule('berneox-rooms', '23 * * * *', 'select berneox.clean()');
