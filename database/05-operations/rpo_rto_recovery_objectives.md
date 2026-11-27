# Recovery Point & Recovery Time Objectives (RPO / RTO)

- **RPO (Recovery Point Objective):** ≤ 5 minutes via continuous PostgreSQL WAL archiving + nightly `pg_dump` verified by `backup-and-pitr-restore.sh verify-pitr`.
- **RTO (Recovery Time Objective):** ≤ 30 minutes via immutable container digest rollback (`deploy-api.sh`) + PostgreSQL PITR restore to target timestamp.
- **Zero Data-Loss Guarantees:** Append-only financial ledger (`billing.payments`) and governance audit partitions (`governance.audit_events`) are never truncated or overwritten in-place.
