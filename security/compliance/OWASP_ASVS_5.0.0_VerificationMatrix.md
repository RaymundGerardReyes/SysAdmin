# OWASP ASVS 5.0.0 Verification Matrix (EduQuest Admin Infrastructure)

| ASVS Control | Requirement | EduQuest Control Implementation | Evidence Artifact |
| --- | --- | --- | --- |
| V2.1 / V3.2 | Server-side session lifecycle & instant revocation | `ApplicationSession` in PostgreSQL + `SessionRevocationValidationMiddleware` (`eq_session_id` / `X-EduQuest-Session-Id`) | [SessionEndpoints.cs](apps/api/src/EduQuest.Api/Endpoints/Identity/Sessions/SessionEndpoints.cs) |
| V4.1 | Deny-by-default authorization & BOLA defense | `ServerAuthorizationService` + `ResourcePolicyEvaluator` + RBAC-first SQL in `PostgresRankedSearchService` | [PostgresRankedSearchService.cs](apps/api/src/EduQuest.Infrastructure/Persistence/Repositories/Reporting/PostgresRankedSearchService.cs) |
| V5.3 | SQL injection & XSS prevention | Parameterized EF Core / Npgsql queries; React JSX escaping; `Semgrep` rules (`eduquest-no-raw-sql-interpolation`, `eduquest-no-dangerously-set-inner-html`) | [semgrep-rules.yml](security/scanners/semgrep-rules.yml) |
| V7.1 / V10 | Tamper-evident audit & append-only ledgers | Partitioned `governance.audit_events`, `SecretRedactionAuditInterceptor`, `REVOKE UPDATE, DELETE, TRUNCATE` on `billing.payments` & `notifications.notification_deliveries` | [AddAccessAndBilling](apps/api/src/EduQuest.Migrations/Migrations/20261126150716_AddAccessAndBilling.cs) |
| V14.2 | No OS/framework leakage on health probes | `BuildVersionInfo` exposes only SemVer + 7-char SHA on `/health/live`, `/health/ready`, `/api/health` | [HealthEndpoints.cs](apps/api/src/EduQuest.Api/Endpoints/Health/HealthEndpoints.cs) |
