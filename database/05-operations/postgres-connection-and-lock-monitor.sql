-- Monitor active connections, lock waits, and long-running transactions
SELECT pid, usename, application_name, state, wait_event_type, wait_event,
       now() - xact_start AS xact_duration, left(query, 120) AS query_snippet
FROM pg_stat_activity
WHERE datname = current_database()
  AND pid <> pg_backend_pid()
ORDER BY xact_start ASC NULLS LAST;
