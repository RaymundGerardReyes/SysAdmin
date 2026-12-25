-- Audit GIN FTS, pg_trgm, and partial unique indexes across EduQuest schemas
SELECT schemaname, tablename, indexname, indexdef
FROM pg_indexes
WHERE schemaname IN ('core', 'identity', 'access', 'billing', 'governance', 'notifications', 'migration', 'outbox')
ORDER BY schemaname, tablename, indexname;
