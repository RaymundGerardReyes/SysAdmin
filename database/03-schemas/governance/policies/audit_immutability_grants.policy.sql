-- Append-only governance audit privileges (includes SELECT + UPDATE(id) for PostgreSQL FOR KEY SHARE FK checks)
GRANT USAGE ON SCHEMA governance TO eduquest_app;
GRANT SELECT, INSERT, UPDATE (id) ON TABLE governance.audit_events TO eduquest_app;
GRANT SELECT, INSERT ON TABLE governance.audit_changes, governance.record_versions TO eduquest_app;
REVOKE DELETE, TRUNCATE ON TABLE governance.audit_events, governance.audit_changes FROM eduquest_app;
