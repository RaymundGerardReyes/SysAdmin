# Changelog

All notable changes to EduQuest are documented in this file.
This project adheres to [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html)
and [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/).

## [Unreleased]

## [1.23.0] - 2026-12-31

### Added
- **Zoho Bigin GET-Only API Gateway (`Integrations:ZohoBigin`):** Added a strictly HTTP `GET`-only, least-privilege `.READ`-scoped gateway covering all 8 Zoho Bigin Multi-DC regions (`Us`, `Eu`, `Au`, `In`, `Cn`, `Jp`, `Sa`, `Ca`) with AES-256-GCM encrypted OAuth 2.0 tokens (`ConnectionId`-bound AAD), Self-Client Grant Code and OAuth 2.0 Browser Redirect onboarding, single-flight token refresh (`<= 4/min` rolling throttle guard), `204`/`304` `If-Modified-Since` handling, `page` → `page_token` cursoring past 2,000 rows, and 6 endpoints under `/api/v1/integrations/zoho-bigin/*`.
- **Reconstructed 9-Column Audit Log Ledger & Pre-Deletion Recovery:** Added 4 PostgreSQL tables (`integrations.zoho_bigin_connections`, `zoho_bigin_parent_cache`, `zoho_bigin_activity_snapshots`, `zoho_bigin_audit_events`) excluded from `ChangeSetAuditCollector` and `ISafeRestoreTargetApplier`, a 5-step GET-only Pre-Flight verifier, and a 15-minute `ZohoBiginSyncWorker` that hydrates `Users`/`Pipelines`/`Contacts`/`Accounts` caches, runs the 3-branch foreign-key join (`"Deals"` → `"Pipelines"`, `"Companies"` → `"Accounts"`), synthesizes `"Added"`/`"Updated"`/`"Deleted"` rows for Talk KPI burst accuracy, and preserves pre-deletion relational links permanently.
- **Zero-CSV / Zero-Sheets Live CRM Intelligence Feed:** Connected `ZohoBiginCrmDataSource` into Tab 1 (`Upcoming Itineraries`), Tab 2 (`Activity Intelligence & Talk KPI` with live open schedules), and Tab 3 (`Auto-Send Schedules` via `CrmScheduleSourceKind.ZohoBiginLiveApi = 3`), with a live/manual toggle preserving manual `.csv`/`.xlsx` upload for 3-year archives and UI-only admin events, plus a Live API Gateway callout on `/reporting`.
- **RBAC Permissions:** Registered `Integrations.GetZohoBiginStatus`, `Integrations.ManageZohoBigin`, and `Integrations.SyncZohoBiginNow` in `PermissionCatalog`.
- **200-Scenario Automated QA Suite & Skill:** Added 50 Unit (`UT-001`–`UT-050`), 50 Integration (`IT-001`–`IT-050`), 50 Regression (`RT-001`–`RT-050`), and 50 Playwright Chromium E2E (`E2E-001`–`E2E-050`) scenarios plus `.agents/skills/zoho-bigin-gateway-qa/SKILL.md`.

### Changed
- Updated `apps/api/openapi/eduquest-api.v1.json` and regenerated `apps/web/src/types/openapi.generated.ts` with zero drift.
- Extended `AGENTS.md`, `.agents/skills/zoho-bigin-gateway-qa/SKILL.md`, and `.agents/skills/eduquest-slice-release/SKILL.md` with Zoho Bigin GET-Only API Gateway, `browserApiFetch`, EF transaction, and SemVer release guardrails.

### Fixed
- **CRM API Client Double-JSON-Serialization:** Removed redundant `JSON.stringify(...)` calls in `crm-intelligence.client.ts` and `crm-distribution.client.ts` when invoking `browserApiFetch` (which already serializes `options.body`).
- **PostgreSQL `NOT NULL` Insert & Sequence Transaction Alignment:** Updated `AuditableEntityInterceptor` to stamp `UpdatedAtUtc`/`UpdatedByActorId` on `EntityState.Added` when EF metadata marks them non-nullable, and switched `CrmDistributionRepository.NextSequenceValueAsync` to `SqlQueryRaw<long>` so `nextval()` shares the active `UnitOfWork` transaction.

### Migration & Rollback Notes
- Database Migrations: Apply `20261231115955_AddZohoBiginGatewayAndAuditCache` and run `--seed-permissions` before starting the `v1.23.0` API.
- Feature Flag Default: `Integrations:ZohoBigin:Enabled` defaults to `false`. Set `Integrations__ZohoBigin__Enabled=true`, `Integrations__ZohoBigin__ClientId`, `ZOHO_BIGIN_OAUTH_CLIENT_SECRET`, and `ZOHO_BIGIN_TOKEN_ENCRYPTION_KEY` (32-byte Base64 AES key) in root `.env` via `dotenvx` to activate live syncing.
- Rollback Target: Previous release `v1.22.0` (`6a9641d` on `SystemAdmin-Internal`). Reverting the migration drops the 4 `integrations.zoho_bigin_*` tables and cached audit snapshots; manual `.csv`/`.xlsx` CRM workflows are unaffected.

## [1.22.0] - 2026-12-31

### Added
- **Needs Payment on Overview:** Bills that reached their reminder date are listed first, with the amount, days left or late, the next action, and a total per currency. Paid bills are recognised from the payment ledger, and voiding the payment brings the bill back.
- **Adjustable Payment Timing:** Each subscription can set its own reminder day and Zoho request day, from 0 to 90 days before the due date. Blank values follow the notification rule.
- **Zoho Expense Purchase Requests:** Each subscription has purchase request details, a renewal summary PDF, a request history, and Retry. With automatic requests on, `PurchaseRequestSchedulerWorker` creates and submits one request per billing period. It never records a payment and never approves a request.
- **Next Due Date with Payment:** Recording a payment suggests the next due date, which is saved only when ticked. The subscription page also has a Set Due Date button.
- **Test Coverage:** Added 30 unit, 30 API, 30 integration, and 30 end-to-end cases. `scripts/run-e2e-live.sh` runs the end-to-end cases with a temporary database and a fake Zoho Expense.

### Changed
- Overdue bills moved from Needs attention to Needs payment. Needs attention now lists only unverified due dates.
- Due date alerts use the date in Manila and the subscription's own reminder days.

### Migration & Rollback Notes
- Database Migrations: Apply `20261231104908_AddPurchaseRequestProfiles` and `20261231112118_AddPurchaseRequestsAndPaymentTiming`, then run `--seed-permissions`, before starting the `v1.22.0` API.
- Zoho Expense Is Off: `Integrations:ZohoExpense:Enabled` defaults to `false`. When enabled, this release accepts only an address on the same computer, so it cannot contact the real Zoho Expense yet.
- Permissions: Existing Finance and Auditor roles need the new `Billing.*` permissions before they can see the panel.
- Rollback Target: Previous release `v1.21.0`. Reverting the migrations permanently deletes purchase request details and history.

## [1.21.0] - 2026-12-31

### Added
- Google Chat keeps unsent drafts in memory for each conversation until you send them or disconnect. Shift+Enter adds a new line.
- Jump to latest lets you return to recent messages without losing your place when new replies arrive.

### Changed
- The Chat panel replaces its floating button while open. The header and reply box stay visible as you scroll, and secondary actions move into the More menu.
- Messages show date separators and distinguish confirmed outgoing replies. The panel adapts to the visible screen when the mobile keyboard opens.

### Fixed
- Switching spaces clears the previous conversation and ignores late responses. A successful send preserves text typed while the request was pending.

## [1.20.0] - 2026-12-30

### Added
- **Encrypted Service Login Passwords:** Administrators can save, replace, or remove the password of a service login. `DatabaseAccountPasswordVault` stores it in `access.service_account_passwords` with AES-256-GCM, bound to its account and version. The API never returns saved passwords in account responses, and the table is excluded from audit capture and safe restore.
- **Grant Seats to Several Employees:** The grant form accepts multiple employees, sends one idempotent command per person, reports each result, and retries only the failed ones. Probationary employees can now be selected; employees on leave cannot.
- **Service Categories:** Creating a service offers preset SaaS categories with suggestions based on the service name.
- **Migration Release Readiness:** The Migration page shows live readiness, contract status, guided rehearsal steps, and cutover policy checks.
- **Payment Review and Billing Overview:** Payments have a review step with the remaining balance for the period, payment history can load older entries, and subscriptions show filters, status counts, and a monthly reserve.
- **Notification Delivery Page:** Added `/notifications/delivery` to show which notification channels are connected.
- **Local Windows Stack:** Added `scripts/local-stack.ps1`, `scripts/local-nginx.ps1`, and `infrastructure/nginx/LOCAL-WINDOWS.md`. Stop and Restart act only on programs under this repository.

### Changed
- Redesigned the notification and account popovers, workspace navigation, record tables, and page headings with the existing palette.
- Services, logins, and people with access now appear together on each service page, in plainer language.
- Google Chat errors name the Google Cloud project to check, and diagnostic logs mask emails, spaces, and client IDs.
- The web proxy returns `503 API_UNREACHABLE` when the API is unavailable instead of failing without an explanation.
- `global.json` now requires .NET SDK `10.0.400` or a later 10.0 feature band.
- **API contract:** `credentialVaultRef` and `credentialVaultUri` are removed from service account requests and responses. Use `password`, `newPassword`, `removePassword`, and `hasStoredPassword`. EduQuest web is the only supported client and ships in the same release.

### Fixed
- **Contract Baselines:** Workbook checks compare against the registered tab and columns. A wrong tab returns `422 SCHEMA_CONTRACT_TAB_MISMATCH` and records nothing; untrusted older baselines show `Unverified` until checked again.

### Migration & Rollback Notes
- Required Secret: Set `SERVICE_ACCOUNT_PASSWORD_KEY` (32 random bytes, Base64) in every environment before saving passwords. Keep a secure backup: saved passwords cannot be read without it.
- Database Migrations: Apply `20261229103747_AddServiceAccountPasswords` before starting the `v1.20.0` API. No new permissions are required.
- Existing Logins: Older text-only vault references never held a password. Save each login's password again before sending it to employees.
- Rollback Target: Previous release `v1.19.0` (`e28300e` on `main`). Reverting the migration permanently deletes the saved passwords.

## [1.19.0] - 2026-12-25

### Added
- **Interactive Per-User Inclusion / Exclusion & Purpose Filter Matrix (`apps/web` + API):** Added `CrmActorFilterHelper`, `CrmDirectoryMatcher` (matching CRM names against `core.employees`, `core.departments`, and `notifications.employee_chat_identities`), and `CrmActorFilterMatrix` (`<search>` presets + container-queried responsive table with inclusion checkboxes, `EMP-*` / email / `Chat Ready` badges, and per-user Purpose dropdowns) while preserving the full discovered roster across recalculations.
- **CSV Export (`CrmBinaryExportFormat.Csv`):** Added RFC-4180 UTF-8 BOM formula-guarded CSV rendering (`CrmCsvRenderer`) for both filtered Upcoming Itineraries (omitting `Task Id`, including `Purpose`) and Activity Intelligence / Talk KPI summaries.
- **Direct Google Chat `.xlsx` / `.csv` / `.pdf` Forwarding (`GoogleChatAttachmentUploader` & `CrmChatDistributionService`):** Implemented `multipart/related` media upload to `POST https://chat.googleapis.com/upload/v1/spaces/{space}/attachments:upload?uploadType=multipart` + deterministic `requestId` message creation via the operator's connected Personal Google Chat OAuth (`chat.messages.create`), plus live Space membership audit (`POST /api/v1/reporting/crm/spaces/{spaceId}/viewer-alignment`).
- **Strict Email-Based View Control & Shared Vault Route:** Added `CrmReportDelivery` (`CRMDEL-00001` append-only ledger) + `CrmReportViewerGrant`, three explicit visibility modes (`RestrictedPortalVaultLink`, `DirectMessagePerAuthorizedEmail`, `DirectSpaceAttachmentWithMembershipAudit`), email-allowlist gated endpoints (`GET /api/v1/reporting/crm/shared/{deliveryId}` and `/download`), and `/reporting/crm-intelligence/shared/[deliveryId]` with view/download audit telemetry.
- **Automated IANA Time-Frame Auto-Send Schedules:** Added `CrmAutoSendSchedule` (`CRMSCH-00001` sequence), `CrmScheduleTimeCalculator` (DST-safe IANA timezone `Once`/`Daily`/`Weekly`/`Monthly` + `EffectiveFrom`→`EffectiveUntil` windowing), `CrmAutoSendSchedulerWorker` (`PeriodicTimer` + `IServiceScopeFactory`), `CrmScheduledAutoSendRunner` (supporting both Staged `.csv`/`.xlsx` files and Linked Google Sheets via `IReadOnlySheetGateway`), `CrmReportDispatchOutboxHandler`, `CrmScheduleDueOutboxHandler`, and Tab 3 (`Auto-Send Schedules & Deliveries`) with Pause/Resume, Run Now, and OAuth health status.
- **Database Migration & RBAC Permissions:** Added EF Core migration `20261225115607_AddCrmDistributionSchedulesAndDeliveries` (schema `reporting`, `NO CYCLE` sequences, role-guarded `eduquest_app` grants), registered `Reporting.ForwardCrmReportToChat`, `Reporting.ManageCrmAutoSendSchedules`, and `Reporting.ViewSharedCrmReport` (also in `SelfAuthenticatedOperations` with handler-level email allowlist enforcement), and extended `OperationalRetentionWorker` to prune expired delivery payloads.
- **Automated Tests:** Added `CrmDistributionAndFilteringTests` (4 backend tests covering positive user inclusion + CSV export, IANA DST-safe schedule calculation, email viewer authorization, and `multipart/related` Google Chat attachment upload) and expanded `crm-intelligence-studio.unit.test.tsx`.

### Changed
- Aligned `ActivityActorDetailView` audit event and data-check field references with the live C# DTO JSON contract (`action`, `module`, `recordNumber`, `field`, `whatNeedsReview`, `suggestedNextStep`).
- Updated `ConventionAndPipelineTests` outbox consumer count (`15` → `17`) and synchronized `apps/api/openapi/eduquest-api.v1.json` + `apps/web/src/types/openapi.generated.ts` with zero drift.

### Migration & Rollback Notes
- Database Migrations: Apply EF Core migration `20261225115607_AddCrmDistributionSchedulesAndDeliveries` and run `--seed-bootstrap` (or `--seed-permissions`) before deploying `v1.19.0` API binaries.
- Rollback Target: Previous release `v1.18.0` (`5203a84` on `main`).

## [1.18.0] - 2026-12-25

### Added
- **CRM Intelligence Studio (Upcoming Itineraries v2.6 + Activity Intelligence / Talk KPI v7.14):** Migrated both legacy Excel VBA reporting workflows into server-authorized `.NET 10` Clean Architecture endpoints (`POST /api/v1/reporting/crm/upcoming-itineraries/analyze`, `/upcoming-itineraries/export`, `/activity-logs/analyze`, `/activity-logs/export`) and a dedicated Next.js workspace studio (`/reporting/crm-intelligence`).
- **RBAC Permissions & Role Mapping:** Added `Reporting.AnalyzeCrmItineraries` and `Reporting.AnalyzeCrmActivityLogs` to `PermissionCatalog`, mapped them to `HRADMIN`, `FINANCE`, `AUDITOR`, and `GOVERNANCEADMIN` in `RoleCatalog` (`ADMIN` retains `*`), and seeded local PostgreSQL via `--seed-bootstrap`.
- **Upcoming Itineraries Engine & Branded Exporters:** Added `UpcomingItinerariesEngine`, `UpcomingItinerariesClassifier`, `UpcomingItinerariesXlsxRenderer` (one-sheet `"Upcoming Itineraries"` workbook using the EduQuest Purple/Gold palette), and `UpcomingItinerariesPdfRenderer` (readability-first A3 Landscape PDF) with pre-metric configurable owner exclusions, internal-only `Task Id` duplicate detection, A–Z Task Owner grouping, and earliest-to-latest `DueDate` sorting.
- **Activity Intelligence & Talk KPI Engine:** Added `CrmActivityEngine`, `CrmActivityActorBuilder`, `TalkKpiBurstClassifier` (Call/Event `Added` credit, standalone `Visit` in `Record Name` for `Added`/`Updated`, Clarence school-visit alias consolidation, 15-minute rolling burst deduplication, and `2026-10-12` / `2026-11-11` policy target stage labeling), `CrmActivityScheduleLoader`, `CrmActivityXlsxRenderer` (multi-sheet workbook plus per-actor sheets), and `CrmActivityPdfRenderer` (company-wide and `SelectedPerson` A3 Landscape PDF).
- **Web CRM Intelligence Studio (`apps/web`):** Added `/reporting/crm-intelligence`, sidebar navigation entry (`CRM Intelligence`), link from `/reporting`, accessible WAI-ARIA tablist switching between Upcoming Itineraries and Activity Intelligence, interactive per-actor Talk KPI evidence drill-down, and one-click `.xlsx`/`.pdf` blob downloads.
- **Automated Tests:** Added `CrmIntelligenceEngineUnitTests` (4 backend tests verifying both engines, exclusions, duplicate IDs, burst deduplication, school-visit alias consolidation, policy stages, and `.xlsx`/`.pdf` rendering) and `crm-intelligence-studio.unit.test.tsx` (2 Vitest tests).

### Changed
- Added `v1/reporting/crm/` to `no-store` cache directives in `apps/web/src/app/api/[...path]/route.ts`.
- Exported updated OpenAPI specification (`apps/api/openapi/eduquest-api.v1.json`) and regenerated `apps/web/src/types/openapi.generated.ts` with zero drift.

### Migration & Rollback Notes
- Database Migrations: None introduced in this release. Run `dotenvx run -f .env -- dotnet run --project apps/api/src/EduQuest.Api/EduQuest.Api.csproj -- --seed-bootstrap` (or `--seed-permissions`) before or during deployment to ensure `Reporting.AnalyzeCrmItineraries` and `Reporting.AnalyzeCrmActivityLogs` exist in `identity.permissions`.
- Rollback Target: Previous release `v1.17.1` (`983bf2c` on `main`).

## [1.17.0] - 2026-12-25

### Added
- `SecurityHeadersMiddleware` emitting `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy`, and `Strict-Transport-Security` (outside Development over HTTPS).
- `RateLimitingExtensions` registering ASP.NET Core `AddRateLimiter` (`Security:RateLimiting`) with per-IP fixed-window policies (`auth-strict`, `credential-redeem`, `gchat-write`) and RFC 7807 `429 Too Many Requests` responses (`RATE_LIMIT_EXCEEDED`, `Retry-After`, `correlationId`).
- `EdgeSecurityHardeningTests` verifying baseline security headers and `429 ProblemDetails` rate-limit enforcement.
- Dedicated `dotnet-postgres-integration` job (`postgres:17-alpine` service container) in `.github/workflows/ci-shift-left-quality-gate.yml` executing all 48 integration tests on every push/PR.
- `scripts/run-integration-tests.sh` (`100755`, LF) auto-loading encrypted `.env` via `dotenvx` and preflighting `eduquest_app` misconfiguration for no-Docker local PostgreSQL integration runs.

### Changed
- Refactored `PostgresTestFixture` with least-privilege sequence grants (`core`, `identity`, `access`, `billing`), `NpgsqlConnection.ClearAllPools()` + parameterized `pg_stat_activity` teardown, and explicit diagnostics for `DockerUnavailableException` and `42501`.
- Placed `UseRateLimiter()` ahead of `CloudflareRealIpAndJwtMiddleware` in `Program.cs` so unauthenticated floods are throttled before JWT/DB work.
- Updated `AGENTS.md` with the no-Docker `EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING` integration test guardrail.

## [1.16.0] - 2026-12-25

### Added
- PostgreSQL `NO CYCLE` business ID sequences (`DEPT-*`, `EMP-*`, `USR-*`, `PAY-*`) with `FromSequence(long)` (`D5` zero-padded) support and optional server-generated `BusinessId` handling on create/record endpoints.
- Idempotent EF Core migration `20261224160701_AddRemainingBusinessIdSequences` with `CREATE SEQUENCE IF NOT EXISTS`, `setval` seeding from existing records, and role-guarded `eduquest_app` grants.
- Creator attribution fields (`CreatedByActorId`, `CreatedByDisplayName`, `CreatedAtUtc`) on `DepartmentDto` and `EmployeeListItemDto`.
- `OperationalRetentionWorker` background service using `PeriodicTimer` and clamped `OperationalRetentionOptions` to prune expired/revoked `ApplicationSessions`, aged `IdempotencyRecords`, and processed (non-dead-lettered) `OutboxMessages` while preserving append-only `AuditEvent` and `Payment` ledgers.
- Backend unit tests in `CoreBusinessIdSequenceUnitTests` and `OperationalRetentionOptionsTests`, plus frontend unit test coverage for searchable department head assignment in `department-clear-head.unit.test.tsx`.

### Changed
- Upgraded `AssignHeadModal` from raw UUID input to a searchable `@`-mention `EntityCombobox` with active/probationary eligibility filtering, UUID validation, submit guards, and live `headEmployeeName` synchronization in `DepartmentListTable`.
- Consolidated duplicated `.Split('|')` cursor logic into shared `KeysetCursorCodec` using `LastIndexOf('|')` across `DepartmentRepository`, `EmployeeRepository`, `ServiceRepository`, and `PaymentRepository`.
- Hardened `.github/workflows/ci-shift-left-quality-gate.yml` to build `EduQuest.Api`, `EduQuest.Migrations`, `EduQuest.Architecture.Tests`, and `EduQuest.Integration.Tests` in `Release` and execute Architecture plus no-Docker unit tests.
- Synchronized OpenAPI contracts (`apps/api/openapi/eduquest-api.v1.json` and `apps/web/src/types/openapi.generated.ts`) with zero drift and updated workspace guardrails in `AGENTS.md`.

### Security
- Pinned transitive NuGet package `Microsoft.Bcl.Cryptography` to `10.0.16` in `Directory.Packages.props` to remediate CVE-2026-128145 (.NET Denial of Service vulnerability).

### Migration Notes
- Apply EF Core migration `20261224160701_AddRemainingBusinessIdSequences` before deploying `v1.16.0` API binaries. The migration is additive and backward-compatible with `v1.15.1`.

## [1.15.1] - 2026-12-10

### Security
- Updated Next.js from 15.2.4 to 15.5.29.
- Updated Playwright from 1.51.0 to 1.56.1 for dependency compatibility and upstream security fixes.

### Changed
- Updated the pnpm dependency lockfile.
- Preserved existing authentication and permission controls.

### Migration & Rollback Notes
- No new database migrations introduced.
- Previous source snapshot: v1.15.0 (5177fa1).

## [1.15.0] - 2026-12-10

### Added
- Branded responsive workspace styling, navigation SVG assets, reusable workspace panels, and shared branding.
- Permission-aware overview dashboard with operational metrics, renewal timeline, notification worklist, and recent audit activity.
- Embedded record details for departments, services, application users, and audit events.
- Employee department filtering and subscription search, due-status filtering, and summary metrics.
- Permission-aware notification Inbox and Rules navigation.

### Changed
- Updated the Google sign-in card and Google Identity Services button integration.
- Replaced navigation role fallbacks with explicit session permission checks.
- Modernized employee, department, service, billing, identity, governance, and migration interfaces.
- Reworked workbook diagnostics and migration rehearsal inputs to require explicit source information.
- Strengthened client-side controlled cutover eligibility through workbook, manifest, and contract matching.
- Extracted reusable controlled cutover fields and notification tabs.

### Fixed
- Corrected skip-to-main-content targets and keyboard focus landmarks.
- Surfaced API loading failures, restricted access, and unavailable records instead of silently presenting empty data.
- Improved notification control visibility based on session permissions.

### Tests
- Updated 7 end-to-end, 3 integration, and 1 unit test files for the revised workspace and migration behavior.

### Migration & Rollback Notes
- Database Migrations: None introduced in this release.
- Rollback Target: Previous release v1.14.0 (e24028d), subject to deployment verification.

## [1.14.0] - 2026-12-07

### Added
- **Progressive Web UI/UX Modernization (`apps/web`)**: Upgraded styling to Tailwind CSS v4 (`@tailwindcss/postcss`, `@theme inline`, `@layer base`/`@layer components`), introduced centralized Motion primitives (`MotionProvider`, `PageEntrance`, `StaggerGrid`, `StaggerItem`, spring `layoutId` active nav pill), added responsive native `<dialog>` `MobileNavDrawer`, reusable `Skeleton`/`KpiGridSkeleton`/`TableSkeleton` and indeterminate `<progress>` `Spinner` primitives, App Router `loading.tsx` boundaries, and polished `Overview`, `Login`, `Dialog`, `DataTable`, `Badge`, and `AlertBanner` surfaces.
- **Credential Release Google Chat Dual-Path Delivery & 1-Click DM Space Linker (`EduQuest.Application` + `EduQuest.Infrastructure` + `apps/web`)**: Extracted shared `GoogleChatUserTokenService`, added `IGoogleChatUserCredentialNoticeSender` / `GoogleChatUserCredentialNoticeSender` as an automatic fallback from the Workspace Chat Bot to the issuing admin's connected Personal Google Chat OAuth (`spaces:findDirectMessage` → `spaces:setup`), added `GoogleChatMemberNameResolver` for human-readable DM names/emails and `CounterpartyUserResourceName` exposure on `GoogleChatSpaceDto`, auto-cached discovered `EmployeeChatIdentity` rows on connect and delivery, added clickable `PortalBaseUrl` fallback resolution, and built `EmployeeChatSpaceLinker` with 2-second live delivery polling and semantic badges in `CredentialReleasesModal`.
- **Google Chat API v1 Write Hardening & Diagnostics (`EduQuest.Api` + `EduQuest.Infrastructure`)**: Added dedicated `NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID` OAuth client pairing, pre-flight `chat.messages.create` write-scope verification (`GCHAT_WRITE_SCOPE_MISSING` re-consent transition), deterministic RFC 4122 UUID `requestId` retry idempotency on Inbox `POST /spaces/{spaceId}/messages`, structured non-secret pathway telemetry (`Inbox` vs `Outbox`, Google `error.status`/`reason`, space, sender email, granted scopes), and independent `GoogleChatInboxApiClientUnitTests` and `GoogleChatUserCredentialNoticeSenderTests`.

### Fixed
- **Service Account & Assignment Lookups (`apps/web`)**: Mapped Zod validation errors per field and trimmed service UUIDs in `CreateServiceAccountModal`, synced `Department` combobox options live on `/core/employees`, enabled `cache: 'no-store'` in `browser-client.ts`, and server-seeded `initialServiceAccounts` with `Promise.allSettled` in `GrantAccessModal`.
- **Google Chat Inbox Polling & OAuth Error Surfacing (`apps/web` + `EduQuest.Infrastructure`)**: Eliminated duplicate `GET .../messages` calls on space selection via an `[isOpen]`-keyed ref effect in `use-google-chat-inbox.ts`, surfaced distinct `invalid_client` vs `unauthorized_client` OAuth exchange diagnostics, and split `ServiceAccountCredentialRotatedOutboxHandler` into its own file to keep every source file `<= 250` lines.

### Migration & Rollback Notes
- **Database Migrations**: None (inherits `v1.12.0`/`v1.13.0` schema; zero new EF Core migrations required).
- **Rollback Target**: Verified `v1.13.0` (`96965f0`).

## [1.13.0] - 2026-12-06

### Added
- **Interactive Animated Organizational Chart (`/core/org-chart`)**: Added live React Flow (`@xyflow/react`) + Dagre (`@dagrejs/dagre`) + Motion (`motion/react`) organizational hierarchy derived directly from `GET /api/v1/core/departments` and `GET /api/v1/core/employees`, featuring cycle-safe forest sanitization, unheaded department unit fallbacks, branch expand/collapse, department and search filtering, Top-to-Bottom / Left-to-Right layout switching, an Employee Detail Drawer with 360 profile links, and `RoleAwareNav` sidebar integration.

### Migration & Rollback Notes
- **Database Migrations**: None (inherits `v1.12.0` schema; zero new backend migrations required).
- **Rollback Target**: Verified `v1.12.0` (`7c83857`).

## [1.12.0] - 2026-12-06

### Added
- **Personal Google Chat Live Inbox (`Integrations.GoogleChat`)**: Added per-user `GoogleChatConnection` (`integrations.google_chat_connections`), AES-256-GCM token encryption bound to `ApplicationUserId` AAD, Google Identity Services OAuth popup flow, spaces/messages/read-state endpoints, and live floating inbox drawer.
- **Multi-Format Downloadable Reports (`.xlsx`, `.csv`, `.pdf`, `.docx`)**: Added `Reporting.ExportReportFiles` permission, server-authorized `users-access-summary` and `monthly-system-purchases` PostgreSQL report builders, pluggable ClosedXML / OpenXML / QuestPDF / UTF-8 BOM CSV renderers with formula-injection protection, BFF `Content-Disposition` header forwarding, and the `/reporting` Export Studio card.

### Fixed
- **Grant Access Service Account Lookup**: Made `serviceId` optional (`Guid?`) on `GET /api/v1/access/service-accounts` so the Grant Access modal loads accounts across all services cleanly (`200 OK`).

### Migration & Rollback Notes
- **Database Migrations**: Applies `20261206033432_AddGoogleChatInboxConnections` (`integrations.google_chat_connections` with `eduquest_app` role grants). Run `--seed-bootstrap` to attach `Reporting.ExportReportFiles` to `HRADMIN` and `FINANCE` roles.
- **Rollback Target**: Verified `v1.11.1` (`0de82cc`).

## [1.11.1] - 2026-12-06

### Fixed
- **Architecture Test Outbox Count (`EduQuest.Architecture.Tests`)**: Updated `OutboxEventHandlers_ShouldRegisterAllTwelveCrossContextConsumers_AndActiveWorker` expected handler count from `13` to `15` to match the 15 distinct `IOutboxEventHandler` registrations including `CredentialReleaseChatOutboxHandler` and `ServiceAccountCredentialRotatedOutboxHandler`.

### Migration & Rollback Notes
- **Database Migrations**: None (inherits `v1.11.0` schema).
- **Rollback Target**: Verified `v1.11.0` (`f16de26`).

## [1.11.0] - 2026-12-06

### Added
- **PostgreSQL Business ID Sequences (`EduQuest.Domain` + `EduQuest.Application` + `EduQuest.Infrastructure` + `EduQuest.Migrations`)**: Added `access.service_business_id_seq` and `billing.subscription_business_id_seq` via additive role-guarded migration `20261206012328_AddBusinessIdSequences` with automatic `setval` alignment and optional server-side `SVC-00001` / `SUB-00001` generation in `CreateServiceHandler` and `CreateSubscriptionHandler`.
- **Creator Attribution Across Services & Subscriptions (`EduQuest.Application` + `EduQuest.Infrastructure` + `apps/web`)**: Added `ActorDisplayNameResolver` batched resolution and `CreatedByDisplayName` + nullable `CreatedAtUtc?` (`.NET 10` `JsonSchemaExporter`-safe) across Services and Subscriptions DTOs, surfaced via reusable `CreatorAttribution` component in `ServiceCatalogTable`, `ServiceDetailHeader`, `SubscriptionDueMonitor`, and `SubscriptionDetailPanel`.
- **Floating Google Chat Quick Panel (`apps/web`)**: Mounted `FloatingGoogleChatWidget` across `WorkspaceLayout` using native `popover="auto"` + `popoverTarget`, `@supports (position-area: block-start)` with fixed bottom-right fallback, `@starting-style` top-layer transitions, and focus restoration on close.
- **Verification Coverage**: Added `register-subscription-and-gchat.unit.test.tsx` and updated `v171-enum-and-caller-regressions.unit.test.tsx`.

### Fixed
- **Register Subscription Modal Service & Cycle Mapping (`apps/web`)**: Replaced raw service ID input with searchable `EntityCombobox` UUIDv7 service selection and aligned `BillingCycle` `1..4` options in `CreateSubscriptionModal` and `subscription.schema.ts`.

### Migration & Rollback Notes
- **Database Migrations**: Apply additive EF Core migration `20261206012328_AddBusinessIdSequences` (creates sequences, aligns `setval` to existing `SVC-*`/`SUB-*` rows, and grants `USAGE, SELECT` to `eduquest_app`).
- **Rollback Target**: Verified `v1.10.1` (`4d85994`). Because the migration is strictly additive, roll back API/Web binaries to `v1.10.1` while keeping the sequences in place rather than executing destructive `Down()` drops.

## [1.10.1] - 2026-12-06

### Fixed
- **EF Core Migration Dollar-Quoting (`EduQuest.Migrations`)**: Fixed `DO $ ... $;` typo to valid PostgreSQL `DO $$ ... $$;` block in `20261206000730_AddCredentialReleasesAndGoogleChatDeliveries` so role-guarded `eduquest_app` grants apply cleanly on PostgreSQL.

### Migration & Rollback Notes
- **Database Migrations**: Supersedes `v1.10.0` migration SQL; apply `20261206000730_AddCredentialReleasesAndGoogleChatDeliveries` from `v1.10.1` and run `--seed-permissions` + `--seed-bootstrap`.
- **Rollback Target**: Verified `v1.9.0` (`a9a83f8`).

## [1.10.0] - 2026-12-06

### Added
- **Employee `@mention` Autocomplete & Remote Fallback (`apps/web`)**: Added optional `mentionTrigger` (`"@"`) normalization to `EntityCombobox` and `matchesMultiTokenQuery` (preserving mid-token email `@` and immutable UUID hidden inputs), enabled `@mention` on `GrantAccessModal`, and wired debounced `/api/v1/core/employees?search=` fallback in `useGrantAccessLookups` when `MAX_EMPLOYEE_LOOKUP_PAGES` is reached.
- **Protected One-Time Credential Releases (`EduQuest.Domain` + `EduQuest.Application` + `EduQuest.Infrastructure` + `EduQuest.Api`)**: Added `CredentialRelease` aggregate (`access.credential_releases`), `IssueCredentialReleaseCommand`, `RevokeCredentialReleaseCommand`, atomic recipient-bound `RedeemCredentialReleaseCommand`, status/history queries, synchronous revocation on `RemoveEmployeeAccessHandler`, vault-pointer rotation invalidation on `UpdateServiceAccountHandler`, offboarding revocation in `EmployeeOffboardingAccessFlagHandler`, 7 RBAC permissions (`PermissionCatalog` / `RoleCatalog`), and OpenAPI contract sync (`eduquest-api.v1.json` + `openapi.generated.ts`).
- **Google Chat API v1 Outbox Channel & Identity Mapping (`EduQuest.Infrastructure` + `EduQuest.Api`)**: Added `notifications.employee_chat_identities` (`users/{numeric_id}` + `spaces/{space_id}`), `IGoogleChatNotificationClient` / `GoogleChatNotificationClient` (typed `HttpClient` + `Google.Apis.Auth` with `chat.bot` scope, `MARKUP_SYNTAX_MARKDOWN` & `MARKUP_SYNTAX_CHAT` mention formatting, `requestId` retry idempotency, and `404 -> Suppressed` fallback), append-only external delivery tracking columns on `notifications.notification_deliveries`, and `CredentialReleaseChatOutboxHandler`.
- **Protected Masked Credential Portal & Existing-Seat Management (`apps/web`)**: Added `/access/credential-releases/[releaseId]` (`CredentialRevealPanel` with masked-by-default display, Show/Hide/Copy/Clear controls, 60s auto-clear, unmount cleanup, zero browser storage), explicit opt-in Google Chat checkbox on `GrantAccessModal`, and `CredentialReleasesModal` on `AccessAssignmentMatrix` active rows.
- **Verification Coverage**: Added `CredentialDistributionUnitTests.cs`, `CredentialLifecycleHandlerUnitTests.cs`, `employee-mention-combobox.unit.test.tsx`, `credential-reveal-panel.unit.test.tsx`, `grant-and-issue-release.integration.test.tsx`, and `assignment-credential-releases-modal.integration.test.tsx`.

### Security
- **Zero-Secret-In-Persistence & No-Cache Redemption**: Kept resolved secrets strictly in request-scoped memory (`ICredentialRedemptionSecretBuffer`) so plaintext credentials never enter PostgreSQL, `outbox.idempotency_records`, audit snapshots, logs, or Google Chat messages, and forced `Cache-Control: no-store, no-cache, must-revalidate` + `Pragma: no-cache` on redemption responses in both `EduQuest.Api` and the Next.js BFF proxy.
- **Security Drift Remediation**: Removed forbidden `CredentialVaultRef` from `ServiceAccountSafeRestoreApplier.Supported` (matching `FieldRestoreMask`), scrubbed `OutboxProcessor` failure messages via `SecretRedactionSanitizer.Scrub`, and aligned `SecretVaultResolver` allowed schemes strictly to `vault://`, `dotenvx://`, and `env://`.

### Migration & Rollback Notes
- **Database Migrations**: Apply additive EF Core migration `20261206000730_AddCredentialReleasesAndGoogleChatDeliveries` (includes role-guarded `eduquest_app` `GRANT SELECT, INSERT, UPDATE` and `REVOKE DELETE, TRUNCATE` on `access.credential_releases` and `notifications.employee_chat_identities`) as `eduquest_migrator` after a verified PostgreSQL backup, then run `--seed-permissions` and `--seed-bootstrap`.
- **Feature Flag Safety**: Keep `Integrations__GoogleChat__Enabled=false` until Workspace Admin Install and the approved production external vault adapter behind `ISecretVaultResolver` are verified.
- **Rollback Target**: Verified `v1.9.0` (`a9a83f8`). Because `20261206000730_AddCredentialReleasesAndGoogleChatDeliveries` is strictly additive, roll back API/Web binaries to `v1.9.0` while keeping the additive schema in place rather than executing destructive `Down()` drops.

## [1.9.0] - 2026-12-05

### Added
- **OpenAPI Contract Hardening (`EduQuest.Api`)**: Added `OpenApiContractHardeningTransformer` marking `Idempotency-Key` required on all mutation endpoints and declaring global `400`/`401`/`403` `ProblemDetails` responses across `/api/v1/*`.
- **Database OpenTelemetry Instrumentation (`EduQuest.Infrastructure`)**: Added `Npgsql.OpenTelemetry` (`10.0.2`) and `OpenTelemetry.Instrumentation.EntityFrameworkCore` (`1.21.0-beta.2`) to distributed tracing and metrics in `OpenTelemetryConfiguration`.
- **CI Live Playwright E2E Gate (`.github/workflows`)**: Added `web-playwright-e2e` job in `ci-shift-left-quality-gate.yml` running Playwright E2E and WCAG accessibility specs against the built Next.js server.
- **Regression Coverage**: Added `V190RegressionTests.cs` covering malformed JSON `400 BAD_HTTP_REQUEST`, non-dangling `Location` headers, and post-interceptor audit timestamps.

### Fixed
- **Edge Error Handling & Location Headers (`EduQuest.Api` + `apps/web`)**: Enabled `RouteHandlerOptions.ThrowOnBadRequest = true` so malformed payloads return structured RFC 9457 `ProblemDetails` (`400 BAD_HTTP_REQUEST`) in Staging/Production, mapped `FluentValidation.ValidationException` (`400 VALIDATION_FAILED`) in `UnderstandableExceptionMiddleware`, aligned `ProblemDetailsError.errors` in `domain.types.ts`, and fixed 4 dangling `Results.Created` `Location` URIs (`AccessAssignments`, `Payments`, `ResourcePolicies`, `Roles`).
- **Post-Interceptor Audit Timestamps (`EduQuest.Infrastructure`)**: Moved change-set capture into `ChangeSetAuditCaptureInterceptor` after `AuditableEntityInterceptor` and `OptimisticConcurrencyInterceptor` so `RecordVersion` snapshots and `AuditChange` records contain real `CreatedAtUtc`/`UpdatedAtUtc` timestamps and exact post-save `RowVersion`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.9.0` (inherits `v1.8.0` schema).
- **Rollback Target**: Verified `v1.8.1` (`c4e1407`) / `v1.8.0` (`044c451`).

## [1.8.1] - 2026-12-05

### Fixed
- **Web Regression Test Matcher (`apps/web`)**: Replaced unescaped `(s)` regex literal in `v180-ui-surfaces.unit.test.tsx` with an exact-false substring assertion so all 54/54 Vitest checks and 21/21 PostgreSQL integration tests pass.

### Migration & Rollback Notes
- **Database Migrations**: None (inherits `v1.8.0` schema).
- **Rollback Target**: Verified `v1.8.0` (`044c451`) / `v1.7.1` (`075e67c`).

## [1.8.0] - 2026-12-05

### Added
- **Schema & Performance Index Migration (`AddPerformanceIndexesAndSchemaHardening`)**: Widened `migration.source_record_provenances.target_business_id` (`varchar(64)` → `varchar(300)`), added explicit `actor_id` + unique `(actor_id, idempotency_key, command_name)` constraint on `outbox.idempotency_records`, and added missing high-traffic PostgreSQL indexes (`ix_outbox_messages_dead_letter`, `ix_application_users_linked_employee_id`, `ix_subscriptions_status_verified_due`, `ix_login_registry_shadow_rows_last_observed`, `ix_employees_duplicate_blocking_key`, and functional `ix_notifications_inbox_lower_scope`).
- **Live Notification Rules Engine (`EduQuest.Infrastructure`)**: Added shared `OutboxNotificationDispatcher` and updated `FutureDueNotificationSchedulerWorker` plus all 10 notification outbox handlers to evaluate `NotificationRules` (`IsEnabled`, `LeadDays`, `Severity`, `TargetRoleOrScope`) with clean default fallback.
- **Wired Remaining UI Action Surfaces (`apps/web`)**: Added `ExternalAccountStatusModal` on Service Accounts, `RebindGoogleIdentityModal` on Application Users, `WorkbookDiagnosticsPanel` (Workbook Inventory & Data Quality Profiler) on `/migration`, `EvaluateDueSweepButton` on `/notifications/rules`, and exposed `externalAccountStatus` on `ServiceEmployeeAccessItemDto` and `AccessAssignmentMatrix`.

### Changed
- **Real Sync Health & Login Registry Reconciliation (`EduQuest.Infrastructure`)**: Replaced hardcoded `"Healthy"` / `utcNow` in `PostgresRankedSearchService.Overview` and `LoginRegistrySheetSynchronizer` with shared `LoginRegistrySyncHealthEvaluator` (`AwaitingFirstSync`, `Healthy`, `Stale`), honored `GoogleSheetsOptions.LoginRegistryTabName`, deduplicated sheet emails, refreshed `LastObservedAtUtc` on unchanged `FullReconcile`, and detected removed rows to revoke access.
- **Google Sheets, Reporting Export & Cutover Fidelity (`EduQuest.Infrastructure`)**: Enabled live header fingerprint validation in `SchemaContractDetector`, preserved 1-based sheet row numbers in `ReadOnlySheetGateway`, switched `BatchedReportingSheetExporter` to `ValueInputOption = "RAW"` (blocking formula injection) with fail-closed live export validation, and upgraded `CanonicalMigrationCutoverService` / `CanonicalAccessBillingCutoverApplier` with two-pass parent-department linking, `Employees.Status`, `OnLeave` standing parity, `BillingMonitor.VerifiedNextDueDate`, and real `DataQualityException` quarantining.
- **Regression Coverage**: Added `V180RegressionTests.cs` and `v180-ui-surfaces.unit.test.tsx`.

### Migration & Rollback Notes
- **Database Migrations**: Apply additive EF Core migration `AddPerformanceIndexesAndSchemaHardening` **after taking a verified PostgreSQL backup** and **before** rolling out `v1.8.0` API containers.
- **Rollback Target**: Verified `v1.7.1` (`075e67c`). Note that `AddPerformanceIndexesAndSchemaHardening` is additive; if rolling back API binaries to `v1.7.1`, keep the widened column and indexes in place rather than running destructive `Down()` drops.

## [1.7.1] - 2026-12-05

### Fixed
- **Outbox Event Deduplication & Worker Audit Fidelity (`EduQuest.Domain` + `EduQuest.Infrastructure`)**: Changed `DomainEventBase.EventId` to `init` so `System.Text.Json` preserves event IDs across outbox retries/replays across all 10 notification handlers, and updated `OutboxProcessor` actor type from `"System"` to `"SystemWorker"`.
- **Pipeline Idempotency, Dispatcher & Audit Guards (`EduQuest.Application` + `EduQuest.Infrastructure`)**: Excluded volatile `PrefetchedSnapshot` from `ExecuteControlledMigrationCutoverCommand` payload hashing, scoped idempotency store keys with a SHA-256 hash of `(ActorId, IdempotencyKey)`, guarded corrupt replay deserialization and catch-block lease release, keyed `ApplicationDispatcher` caches by `(RequestType, ResponseType)`, normalized `IdempotencyKey <= 128` chars before audit persistence, skipped auditing `OperationCanceledException` as `UNHANDLED_EXCEPTION`, and guarded `UnitOfWork.RollbackAsync` in catch blocks.
- **Cloudflare Access Auth & Dev Session Hydration (`EduQuest.Api` + `EduQuest.Infrastructure`)**: Preferred Cloudflare Access `email` over opaque `sub` UUIDs in `CloudflareRealIpAndJwtMiddleware`, hydrated local Development sessions via `ISessionRevocationChecker` when `RequireCloudflareJwt=false`, and made `CloudflareAccessJwtValidator` fail closed (`401 CF_JWKS_UNAVAILABLE`) on JWKS fetch failures.
- **SafeRestore Vault Preservation & Unsupported Field Guard (`EduQuest.Application` + `EduQuest.Infrastructure`)**: Exempted valid `CredentialVaultReference` URIs (`dotenvx://`, `vault://`, `env://`) and `null` from `[REDACTED]` scrubbing while still redacting raw secrets, and enforced `SafeRestoreFieldGuard` across all 7 entity appliers to return `422 SAFE_RESTORE_FIELD_UNSUPPORTED` on non-restorable fields.
- **Migration Quality Cursor Pagination (`EduQuest.Infrastructure`)**: Encoded composite `(IsBlocking, Id)` cursors in `MigrationRepository.ListQualityExceptionsAsync` so non-blocking rows are not dropped across pages.
- **Web Enum Alignment, API Callers & BFF Proxy (`apps/web`)**: Centralized 1-based C# numeric enums in `src/lib/enums.ts` and fixed `CreateSubscriptionModal`, `Employee360LifecycleActions`, `QualityExceptionQueue`, and `NotificationRuleEditor`; fixed `audit.client.ts` query params (`targetEntityType`/`targetEntityId`), `/access/assignments` service-scoped loading, `SubscriptionDetailPanel` initial status hydration, `VersionDiffViewer` status `3` (`MissingInTargetVersion`), and BFF cookie clearing on `401` from `/sign-out`.

### Changed
- **Repository Hygiene & Regression Coverage**: Removed 43 empty scaffold folders in `apps/api/src` and 5 dead files in `apps/web/src`, fixed UUIDv7 prefix-slice collisions in integration test fixtures, and added `V171RegressionTests.cs` and `v171-enum-and-caller-regressions.unit.test.tsx`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.7.1` (zero schema or breaking OpenAPI contract changes).
- **Rollback Target**: Verified `v1.7.0` (`abeb2e0`).

## [1.7.0] - 2026-12-05

### Added
- **Fresh Database Bootstrap (`--seed-bootstrap`)**: Added `RoleCatalog` (`ADMIN`=`*`, `HRADMIN`, `ITOPS`, `FINANCE`, `AUDITOR`, `GOVERNANCEADMIN`, `SECURITYADMIN`, `STAFF`), `BootstrapSeeder`, and the `--seed-bootstrap` CLI switch in `Program.cs`. Idempotently seeds all `PermissionCatalog` permissions, default roles, role-permission mappings, and the first super-admin from `EDUQUEST_BOOTSTRAP_ADMIN_EMAIL` / `EDUQUEST_BOOTSTRAP_ADMIN_NAME`, safely refusing to create another super-admin if an active wildcard super-admin already exists.
- **Subscription Lifecycle Status (`Billing.ChangeSubscriptionStatus`)**: Added `Subscription.ChangeStatus`, `ChangeSubscriptionStatusCommand` (`POST /api/v1/billing/subscriptions/{subscriptionId}/status`) supporting `Active`, `Paused`, and terminal `Cancelled` states (enforcing optimistic concurrency, `AuditReason >= 10`, and payment blocking via `EnsureEligibleForPayment`), plus `ChangeSubscriptionStatusModal` on `/billing/subscriptions/[subscriptionId]`.
- **Application User Suspension (`Identity.SuspendApplicationUser`)**: Added `ApplicationUser.Suspend`, `SuspendApplicationUserCommand` (`POST /api/v1/identity/users/{userId}/suspend`) revoking all active sessions and enforcing the `412 AUTHZ_LAST_SUPER_ADMIN_PROTECTED` guard, plus the `Suspend` action in `ApplicationUserTable`.
- **OpenAPI & TypeScript Parity**: Hardened `--export-openapi` loopback client (`SocketsHttpHandler { UseProxy = false }`), re-exported `eduquest-api.v1.json`, and regenerated `openapi.generated.ts` with zero drift (`91/91` routes).

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.7.0`. Run `migrate -> --seed-permissions -> --seed-bootstrap` on fresh environments, or `--seed-permissions` on existing environments to register `Billing.ChangeSubscriptionStatus` and `Identity.SuspendApplicationUser`.
- **Rollback Target**: Verified `v1.6.1` (`e12718f`) / `v1.6.0` (`b84670d`).

## [1.6.1] - 2026-12-05

### Fixed
- **RBAC Source-of-Truth & Case-Insensitivity (`apps/api` + `apps/web`)**: Hydrated PostgreSQL `identity.user_roles` and `identity.permissions` into `CurrentActorContext` during active session validation (`PostgresSessionRevocationChecker` + `SessionRevocationValidationMiddleware`), updated `NotificationRepository` and `PostgresRankedSearchService.Overview` to match `recipient_scope` case-insensitively (`lower(recipient_scope) = ANY(...)`), and updated `hasAnyRole` + `RoleAwareNav` to treat `'*'` as super-admin, compare role codes case-insensitively, and gate navigation items on `PermissionCatalog` codes.
- **Migration Wizard Manifest Hash & Cutover Correctness (`apps/api` + `apps/web`)**: Added an editable `Manifest Hash` input to `ControlledSheetImportWizard` (preserving dry-run default only when `isDryRun` is enabled), derived `LinkedEmploymentStanding` from `linkedEmp.IsCurrentlyEmployed` on both create and update in `CanonicalMigrationCutoverService`, and aligned `CanonicalAccessBillingCutoverApplier` default currency to `PHP`.

### Changed
- **250-Line Taxonomy Compliance & Guard Enforcement**: Split all 13 hand-authored files exceeding 250 lines (`AccessControlCommands`, `EmployeeCommands`, `ApplicationUserCommands`, `UserAndAccessControlEndpoints`, `ApplicationUser`, `ApplicationUserRepository`, `PostgresRankedSearchService`, `entity-combobox.tsx`, `grant-access-modal.tsx`, `google-login-card.tsx`, and 3 integration test files), renamed `*WaveAFeatures.cs` to domain-named one-file-per-operation files, removed 23 empty scaffold folders in `EduQuest.Application/Features`, and wired `scripts/enforce-max-lines-guard.sh` into `.githooks/pre-commit` and `ci-shift-left-quality-gate.yml`.
- **Regression Tests**: Added DB uppercase `ADMIN` and custom-permission navigation tests in `session-context-and-rbac.integration.test.tsx` and added `WaveACBusinessGuardsIntegrationTests.cs`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.6.1` (zero schema or OpenAPI contract changes).
- **Rollback Target**: Verified `v1.6.0` (`b84670d`) / `v1.5.0` (`3f24249`).

## [1.6.0] - 2026-12-05

### Added
- **Controlled Live Migration Cutover (`apps/api` + `apps/web`)**: Added `POST /api/v1/migration/rehearsals/cutover` (`Migration.ExecuteControlledCutover`), `ICanonicalMigrationCutoverService`, `CanonicalMigrationCutoverService`, and `CanonicalAccessBillingCutoverApplier` wiring `CanonicalObservationAssembler` across all 5 Google Sheets adapters. Enforces server authorization before external Google Sheets snapshot pre-fetch (zero HTTP I/O inside Stage 8 `UnitOfWork` transactions), TOCTOU `ManifestHash` drift checks (`409 MIGRATION_MANIFEST_DRIFT`), workbook-scoped blocking exception checks (`412`), prior balanced `PASS` rehearsal verification (`412`), `GoogleIdentity` bound-email protection (`409 MIGRATION_BOUND_EMAIL_MISMATCH`), and `SourceRecordProvenance` persistence.
- **Migration Wizard Step 4 & Tests (`apps/web`)**: Added `executeControlledCutover` in `migration.client.ts`, Step 4 Controlled Live Cutover confirmation panel in `ControlledSheetImportWizard`, synced `openapi.generated.ts` (`89/89` `/api/v1/*` routes covered), and added `controlled-live-cutover.integration.test.tsx`.

### Removed
- **Dead Scaffolding Cleanup (`apps/api`)**: Removed verified zero-reference legacy files (`Slice0FailClosedGuards.cs`, `EntityMappingProvenance.cs`, `LoginRegistrySyncRun.cs`).

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.6.0`. Run `--seed-permissions` to ensure `Migration.ExecuteControlledCutover` is present in `identity.permissions`.
- **Rollback Target**: Verified `v1.5.0` (`3f24249`) / `v1.4.0` (`52ede55`) / `v1.3.2` (`7a88c09`).

## [1.5.0] - 2026-12-05

### Added
- **Governance Audit Detail, Record Versions & Outbox DLQ (`apps/api` + `apps/web`)**: Added `GET /api/v1/governance/audit/events/{auditEventId}`, `GET /api/v1/governance/safe-restore/versions`, `GET /api/v1/governance/outbox/dead-letters`, and ambient-transaction `POST /api/v1/governance/outbox/dead-letters/{outboxMessageId}/replay` (enforcing a manual replay cap of 3 successful replays), wired into `AuditEventDetailDrawer`, a live Record Version History picker (removing the hardcoded placeholder UUID), and `/governance/outbox`.
- **Notifications Inbox Operations (`apps/api` + `apps/web`)**: Added dedicated `POST /api/v1/notifications/{notificationId}/dismiss` and actor-scoped `POST /api/v1/notifications/read-all` (atomic `ExecuteUpdateAsync` incrementing `RowVersion` and audit timestamps) and wired both into `NotificationList` and `NotificationCenterPopover`.
- **Outbox-Isolated Reporting Google Sheets Export (`apps/api` + `apps/web`)**: Added `POST /api/v1/reporting/exports/sheet` (`dryRun: true` synchronous local count; `dryRun: false` stages `ReportingExportRequestedDomainEvent` inside Stage 8 with zero external HTTP I/O inside DB locks), registered the 13th `IOutboxEventHandler` (`ReportingExportRequestedOutboxHandler`), and mounted `SheetExportCard` on `/reporting`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.5.0`. Run `--seed-permissions` in target environments to ensure all Wave B `PermissionCatalog` codes are present.
- **Rollback Target**: Verified `v1.4.0` (`52ede55`) / `v1.3.2` (`7a88c09`).

## [1.4.0] - 2026-12-05

### Added
- **Identity Users & RBAC/ABAC UI (`apps/web`)**: Wired all 12 Identity/Access Control Wave A routes — Create/Edit User modals with employee lookup, Sessions & Roles drawer (`assignUserRole`, `revokeUserRole`, `listUserSessions`), and dedicated `/identity/roles` page for RBAC role/permission matrices and scoped ABAC Allow/Deny resource policies.
- **Core Detail Management (`apps/web`)**: Added `Edit Profile` modal on Employee 360 (`PUT /api/v1/core/employees/{employeeId}`) and inline Edit Department / Assign Head / Clear Head controls on `/core/departments/[departmentId]`.
- **Access & Billing Detail Hydration (`apps/web`)**: Hydrated `/access/services/[serviceId]` (`GET/PUT /api/v1/access/services/{id}`), added Edit/Rotate Vault modal on Service Accounts (`GET/PUT /api/v1/access/service-accounts/{id}`), and replaced full-array lookup on `/billing/subscriptions/[subscriptionId]` with direct `GET/PUT /api/v1/billing/subscriptions/{id}` plus billing-cycle verification reset warning.
- **Workspace Guardrails**: Added root `AGENTS.md` and `.agents/skills/eduquest-slice-release/SKILL.md`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.4.0` (zero backend schema or OpenAPI contract changes).
- **Rollback Target**: Verified `v1.3.2` (`7a88c09`) / `v1.3.0` (`dac9238`).

## [1.3.2] - 2026-12-04

### Fixed
- **Integration Tests & CI Gate (`apps/api`, `.github/workflows`)**: Added shared `IntegrationTestWebHostExtensions.ConfigureStagingTestHost` helper supplying deterministic test-only Cloudflare Access / Google OIDC configuration for all 7 `Staging` integration test factories, and wired `EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING` to the PostgreSQL 17 CI service container in `api-ci-staging.yml`.
- **Nginx & Next.js BFF Session Boundary (`infrastructure/nginx`, `apps/web`)**: Routed browser `/api/v1/` traffic in `eduquest.tunnel.server.conf` through `eduquest_web` so the Next.js BFF hydrates and clears `HttpOnly` `eq_session_id` cookies reliably, forwarded `CF-Connecting-IP` and `User-Agent` headers through the BFF proxy and `server-fetch.ts`, stamped `X-Correlation-Id` on public auth/health routes in `middleware.ts`, and added a fail-closed redirect to `/login` in `(workspace)/layout.tsx` when `resolveServerSession()` returns `null`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.3.2`.
- **Previous Stable Baseline / Rollback Target**: `v1.3.0` (`dac9238`) / `v1.3.1` (`f9b30ee`).

## [1.3.1] - 2026-12-03

### Fixed
- **Command Pipeline & Concurrency (`apps/api`)**: Prevented `IdempotencyBehavior` from releasing an in-progress lease after a committed inner transaction if `MarkCompletedAsync` fails, and eliminated phantom `RowVersion + 1` drift on no-op updates across `DepartmentCommands`, `AccessWaveAFeatures`, and `BillingWaveAFeatures`.
- **Department Hierarchy Integrity (`apps/api`)**: Added parent existence, active-status, and circular hierarchy (`DEPARTMENT_HIERARCHY_CYCLE`) validation to `UpdateDepartmentHandler`.
- **Identity & Core Web Wiring (`apps/web`)**: Replaced the single-user `/sessions/current` stub on `/identity/users` with live `GET /api/v1/identity/users`, fixed the `Active` status badge check in `ApplicationUserTable`, wired `SignOutButton` and BFF cookie clearing for `POST /api/v1/identity/sessions/current/sign-out`, wired `DELETE /api/v1/core/departments/{id}/head`, added double-submit protection and error surfacing to Core forms, and added unit regression tests.

### Security
- **Fail-Closed Auth & Trace Propagation (`apps/api`, `apps/web`)**: Hardened `ServerAuthorizationService` to fail closed on missing, revoked, or expired `SessionId` without falling back to `actorId`/email; added out-of-band `Denied` audit recording in `ServerAuthorizationCommandBehavior` (preserving the locked 6-behavior pipeline order); and propagated `X-Correlation-Id` upstream in Next.js `middleware.ts`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.3.1`.
- **Previous Stable Baseline / Rollback Target**: `v1.3.0` (`dac9238`).

## [1.3.0] - 2026-12-01

### Added
- **Identity & Access Control (`apps/api`)**: Added canonical `PermissionCatalog`, idempotent `PermissionCatalogSeeder` (`--seed-permissions`), `IAccessControlRepository`, full User/Role/Permission/ResourcePolicy CRUD & session listing endpoints (`/api/v1/identity/*`), and self-scoped `POST /api/v1/identity/sessions/current/sign-out` with privilege-escalation and last-super-admin lockout guards.
- **Core, Access & Billing Wave A CRUD (`apps/api`)**: Added `ClearDepartmentHead`, `UpdateEmployeeProfile` (with self-excluded duplicate check), `GetServiceById` / `UpdateService`, `GetServiceAccountById` / `UpdateServiceAccount`, and `GetSubscriptionById` / `UpdateSubscription` (preserving manual `VerifiedNextDueDate` and resetting `VerificationStatus` on `BillingCycle` change).
- **Architecture Parity Guards (`EduQuest.Architecture.Tests`)**: Added `AllControlledCommands_ShouldHaveCorrespondingFluentValidator` and `AllOperations_ShouldBeRegisteredInPermissionCatalog`, plus missing validators (`AssignDepartmentHeadValidator`, `UpdateEmployeeDepartmentValidator`, `TriageQualityExceptionValidator`).
- **Grant-Access UX (`apps/web`)**: Added searchable `EntityCombobox` UI primitive and `use-grant-access-lookups` hooks for the grant-access modal, plus synced OpenAPI TypeScript contract (`openapi.generated.ts`).

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.3.0` (run `dotnet run --project apps/api/src/EduQuest.Api -- --seed-permissions` to seed new `identity.permissions` codes idempotently).
- **Previous Stable Baseline / Rollback Target**: `v1.2.0` (`e46fbb0`).

## [1.2.0] - 2026-11-28

### Added
- **Governance & Outbox (`apps/api`)**: Added `RecordFieldsRestoredDomainEvent`, `HeadingSectionVisibilityChangedDomainEvent`, and `GovernanceAndSecurityOutboxHandlers`, plus `OutboxProcessorIsolationTests` and `SecurityHardeningTests`.
- **Workspace Workflows (`apps/web`)**: Added `create-service-account-modal`, `create-subscription-modal`, `employee-360-lifecycle-actions`, `use-google-identity-button` hook, and validation schemas for access accounts and services.

### Changed
- **Backend Persistence & Outbox (`apps/api`)**: Hardened `OutboxProcessor`, `UnitOfWork`, `SafeRestoreRecordFields`, `DocumentSectionVisibility`, and `NotificationTriggerType`.
- **Legacy Sheets Pipeline (`apps/sheets-legacy`)**: Hardened Phase 5 safety gates (`EQ5_05`, `EQ5_06`), Phase 6 exception register (`EQ6_08`), Phase 7 concurrency/locking/verification (`EQ7_05`, `EQ7_06`, `EQ7_07`, `EQ7_10`), and Phase 8 rehearsal modules (`EQ8_01`–`EQ8_03`, `EQ8_05`).
- **Frontend Clients & UI (`apps/web`)**: Expanded API client parity (`employees`, `users`, `migration`, `notifications`), `controlled-sheet-import-wizard`, `service-account-table`, `subscription-due-monitor`, and `error-translator`.
- **End-to-End Tests (`apps/web/tests/e2e`)**: Expanded all 8 Playwright domain suites across Identity, Core, Access, Billing, Governance, Notifications, Migration, and Reporting/WCAG.
- **Release Metadata**: Synchronized `apps/web/package.json` to `1.2.0` to match root `VERSION` and root `Directory.Build.props`.

### Security
- **Auth & Policy Hardening (`apps/api`, `apps/web`)**: Hardened `GoogleOidcHandler`, `ResourcePolicyEvaluator`, `SecretVaultResolver`, `Slice0FailClosedGuards`, `middleware.ts`, `session.server.ts`, and `google-login-card.tsx`.

### Migration & Rollback Notes
- **Database Migrations**: None required for `v1.2.0`.
- **Previous Stable Baseline / Rollback Target**: `v1.1.0` (`f7257a4`).

## [1.1.0] - 2026-11-28

### Added
- Wire live Google Sheets API v4 integration (`GoogleSheetsOptions`, `GoogleSheetsServiceFactory`, `ReadOnlySheetGateway`, and `BatchedReportingSheetExporter`) with least-privilege OAuth2 scopes (`SpreadsheetsReadonly` vs. `Spreadsheets`), transient retry backoff, and dry-run fallback when unconfigured.
- Wire `LoginRegistryFastSyncWorker` and `LoginRegistryFullReconcileWorker` to `GoogleSheetsOptions.LoginRegistrySpreadsheetId` with safe no-op skip when unconfigured.
- Add `AddEduQuestApplicationPipeline()` DI extension and reproducible native PostgreSQL integration test runner (`infra/scripts/run-integration-tests.sh`).

### Fixed
- Override value-based `Equals` and `GetHashCode` on `SectionHierarchyPath` so `RestoreHeadingSectionHandler` resolves canonical paths instead of failing on `Segments` reference inequality.
- Apply `.ValueGeneratedNever()` across all 24 remaining EF Core entity configurations to prevent `DbUpdateConcurrencyException` on client-generated `Guid` inserts.
- Split `pg_terminate_backend` and `DROP DATABASE` in `PostgresTestFixture.DisposeAsync()` to eliminate PostgreSQL `25001` pipeline cleanup errors and guard early disposal.
- Fix integration test harness DI scoping, business-ID slice bounds, audit ordering lookup, and version-number seeding across `EduQuest.Integration.Tests` (15/15 passing).

## [1.0.1] - 2026-11-27

### Fixed
- Allow `https://accounts.google.com` in Next.js Content-Security-Policy directives (`script-src`, `style-src`, `connect-src`, `frame-src`) and add GIS initialization polling fallback in `GoogleLoginCard`.
- Fix `isUnboundIdentityError` to inspect `err.translated.errorCode` for automatic first-login account-linking transition.
- Configure `.ValueGeneratedNever()` on `ApplicationSession.Id` and `ExternalIdentity.Id` in EF Core to prevent `409` optimistic concurrency conflicts on first-login binding.
- Grant `SELECT` and `UPDATE (id)` on `governance.audit_events` (plus `SELECT` on `audit_changes` and `record_versions`) to `eduquest_app` for PostgreSQL `FOR KEY SHARE` foreign-key checks.

## [1.0.0] - 2026-11-27
### Added
- Production-ready `v1.0.0` operational cutover baseline across `.NET 10` API, Next.js 15 BFF Web UI, and Google Apps Script Phases 0–8.
- `infrastructure/docker/Dockerfile.web` (standalone Next.js non-root container with `/api/health` probe) and `infrastructure/nginx/*` reverse-proxy & security header configuration.
- Complete GitHub Actions CI/CD parity workflows (`ci-shift-left-quality-gate.yml`, `contract-and-migration-rehearsal-gate.yml`, `security-sast-sca-secrets-gate.yml`, `release-readiness-verification.yml`, `semver-trunk-release-gate.yml`).
- Security & compliance artifacts (`security/scanners/semgrep-rules.yml`, `zap-dast-baseline.conf`, `OWASP_ASVS_5.0.0_VerificationMatrix.md`, `PH_DPA_NPC_ComplianceChecklist.md`, `STRIDE_ThreatModel_Registry.md`, `TrustBoundary_DataFlow_Specification.md`).
- Database backup/PITR operations (`database/05-operations/backup-and-pitr-restore.sh`, `explain-analyze-index-audit.sql`, `postgres-connection-and-lock-monitor.sql`, `rpo_rto_recovery_objectives.md`) and `README.md` production cutover runbook.

## [0.8.0] - 2026-11-27
### Added
- `apps/web` Wave 2 UI modules & App Router pages: `Notifications` (`NotificationCenterPopover` with visibility-aware polling backoff, `NotificationList`, `NotificationRuleEditor`, `/notifications`, `/notifications/rules`), `Reporting` (`GlobalCommandSearch` `Ctrl+K` modal & `<search>` landmark, `RankedSearchResults`, live `/overview` KPI dashboard & `/reporting`), and `Migration` Control Plane (`ContractRegistryStatus`, `QualityExceptionQueue` triage, `ControlledSheetImportWizard`, `ReconciliationScorecard`, `/migration`, `/migration/quality-exceptions`, `/migration/rehearsals/[runId]`).
- Full 19-file Vitest unit/integration suite and all 8 Playwright E2E specs across Slices 1–8.
- `apps/sheets-legacy` Phases 7–8 (`EQ7_01`–`EQ7_11` controlled writes with `LockService.getDocumentLock()`, optimistic `rowVersion` guards, dry-run planner, post-write verification, and append-only audit log; `EQ8_01`–`EQ8_05` deterministic manifest, immutable source snapshot, chunked staging loader, count-equation reconciler, and rehearsal scorecard).

## [0.7.0] - 2026-11-27
### Added
- `apps/web` Next.js 15 App Router platform shell (`layout.tsx`, `(workspace)/layout.tsx`, `middleware.ts` fail-closed session/Zero-Trust guard, `/api/health`, `/api/[...path]` BFF proxy, and `globals.css` with `light-dark()` + `@media (prefers-color-scheme: dark)` theming, container-queried responsive tables, and native modal `<dialog>` scroll containment).
- OpenAPI 3.x zero-drift TypeScript client typegen (`scripts/generate-openapi-types.mjs` -> `src/types/openapi.generated.ts`), `browserApiFetch` with `Idempotency-Key` injection, `serverApiFetch` BFF header forwarding, and `translateProblemDetails` domain error guidance.
- Wave 1 operational UI modules, pages, and Zod schemas across `Identity` (`/login`, `/identity/users`, `/identity/users/sync-health`), `Governance` (`/governance/audit`, Safe Field Restore wizard, Heading Section Visibility drawer), `Core` (`/core/departments`, `/core/employees`, Employee 360 profile), `Access` (`/access/services`, `/access/assignments`, Service Accounts), and `Billing` (`/billing/subscriptions`, verified due-date modal, append-only `PaymentLedgerTable`).
- 14 Vitest unit & integration test files (18 tests passing) and 5 Playwright E2E specs for Slices 1–4.

## [0.7.0] - 2026-11-27
### Added
- `apps/web` Next.js 15 App Router platform shell (`layout.tsx` with `<meta name="color-scheme" content="light dark">` and skip-link navigation, fail-closed `middleware.ts`, server-side BFF `serverApiFetch` & `resolveServerSession`, browser idempotency/ProblemDetails client, and `/api/health` version/SHA endpoint).
- Deterministic OpenAPI TypeScript codegen (`apps/web/scripts/generate-openapi-types.mjs` -> `src/types/openapi.generated.ts`) with `--check` zero-drift verification.
- Accessible native `<dialog>` (`showModal()`), container-queried responsive `DataTable`, `<search>` `FilterToolbar`, `AccessibleField`, `OptimisticVersionGuard`, and truth-preserving `AccountVsAccessBadge` / `BillingDueBadge` primitives.
- Operational Wave 1 UI modules across Slices 1–4 (`Identity`, `Governance` Audit/SafeRestore/SectionVisibility, `Core` Departments & Employee 360, `Access` Services/ServiceAccounts/Assignments, and `Billing` Subscriptions & Append-Only Payment Ledger), plus Vitest unit/integration suites and 5 Playwright E2E specs.

## [0.6.0] - 2026-11-27
### Added
- `Migration` bounded context (`migration` schema) across Domain, Application, Infrastructure, and Minimal API (`ContractEndpoints`, `RehearsalEndpoints`, `LoginRegistrySyncEndpoints`), including `ContractRegistrySnapshot`, `DataQualityException`, `MigrationRun`, `SourceRecordProvenance`, `LoginRegistryShadowRow`, `ReconciliationEquationPolicy`, and `MigrationControlPlaneIntegrationTests`.
- Live Google Sheets schema contract registry & detector (`SchemaContractRegistry`, `SchemaContractDetector` with permanent `ThirdPartyLegacyV1` hard-block), read-only versioned adapters, `LoginRegistryDiffEngine`, `LoginRegistrySheetSynchronizer`, and `LoginRegistryFastSyncWorker` / `LoginRegistryFullReconcileWorker`.
- `apps/sheets-legacy` Phases 0–6 (`EQ0_*` through `EQ6_*`) V8 Google Apps Script read-only pipeline (`spreadsheets.readonly` scope, zero sheet mutations).

## [0.5.0] - 2026-11-27
### Added
- `Notifications` bounded context (`notifications` schema) across Domain, Application, Infrastructure, and Minimal API (`NotificationEndpoints`), including `NotificationRule`, deduplicated `Notification`, append-only `NotificationDelivery`, 6 Outbox domain-event subscribers, and `FutureDueNotificationSchedulerWorker`.
- `NotificationRuleSafeRestoreApplier` registered for SafeRestore while excluding `NotificationDelivery` (enforced by Architecture tests).
- `Reporting` read model (`PostgresRankedSearchService` + `RankedSearchEndpoints` + `BatchedReportingSheetExporter`) with authorization-first SQL `tsvector`/trigram 5-tier search, `DocumentSectionVisibility` SQL pushdown, and workspace `OverviewDashboardDto` KPI aggregations.
- EF Core migration `AddNotificationsAndReporting` (`pg_trgm`, GIN FTS/trigram indexes, and role-guarded append-only `notification_deliveries` revoke) + `NotificationsAndSearchIntegrationTests`.

## [0.4.1] - 2026-11-27
### Added
- Deterministic CLI OpenAPI 3.x document export (`--export-openapi <path>` in `Program.cs` -> `apps/api/openapi/eduquest-api.v1.json`) and `OpenApiContractVerificationTests` in `EduQuest.Architecture.Tests`.
- Dual-mode `PostgresTestFixture` supporting both `Testcontainers.PostgreSql` and native PostgreSQL 17 (`EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING`) with live `eduquest_app` append-only SQLSTATE `42501` verification on `billing.payments`.
- Populated `apps/api/Dotenvxfile` and ignored local `*.zip` archives in `.gitignore`.

## [0.4.0] - 2026-11-26
### Added
- `Access` bounded context (`access` schema) across Domain, Application, Infrastructure, and Minimal API (`ServiceEndpoints`, `ServiceAccountEndpoints`, `AccessAssignmentEndpoints`), including `SharedAccountProtectionPolicy`, `CredentialVaultReference` pointers, and `EmployeeOffboardingAccessFlagHandler` (`Core -> Outbox -> Access`).
- `Employee360Profile` entitlement projection (`ActiveAssignmentCount`, `PendingOffboardingCount`, and active/pending-offboarding `AccessAssignment` items).
- `Billing` bounded context (`billing` schema) across Domain, Application, Infrastructure, and Minimal API (`SubscriptionEndpoints`, `PaymentEndpoints`), including `BillingDueStatusCalculator`, `UnverifiedDueDateCannotBeMarkedPaidRule`, `Money` (`numeric(18,4)` + ISO-4217 currency), and strictly append-only `Payment` ledger with compensating `VoidEntry` rows.
- `ISafeRestoreTargetApplier` implementations for `Service`, `ServiceAccount`, and `Subscription` (explicitly excluding `Payment`, enforced by `SafeRestoreAppliers_ShouldExcludeAppendOnlyPaymentLedger`).
- EF Core migration `AddAccessAndBilling` with role-guarded `REVOKE UPDATE, DELETE, TRUNCATE ON billing.payments FROM eduquest_app`, plus `AccessAndBillingIntegrationTests`.

## [0.3.0] - 2026-11-26
### Added
- `Governance` bounded context (`governance` schema) across Domain, Application, Infrastructure, and Minimal API (`AuditEndpoints`, `SafeRestoreEndpoints`, `SectionVisibilityEndpoints`), with `SecretRedactionAuditInterceptor` and `GovernanceBackboneIntegrationTests`.
- `Core` bounded context (`core` schema) across Domain, Application, Infrastructure, and Minimal API (`DepartmentEndpoints`, `EmployeeEndpoints`) with `DepartmentMustBeActiveRule`, `DuplicatePersonDomainPolicy`, `EmployeeStatusChangedOutboxHandler`, `CoreSafeRestoreAppliers`, and `CoreMasterDataAndOffboardingTests`.
- Cached `BuildVersionInfo` (`AssemblyInformationalVersionAttribute`) reporting `version`, `commitSha`, and `informationalVersion` on `/health/live` and `/health/ready`, plus strict SHA parity verification in `infra/scripts/deploy-api.sh`.
- True SemVer 2.0.0 pre-release and `+build` metadata parsing in `Directory.Build.props`, plus automated release bump guard (`infra/scripts/bump-version.sh`).
- Initial EF Core baseline migration (`InitialOutboxIdentityGovernanceAndCore`) including conditional `eduquest_app` least-privilege `governance` grants/revokes.

### Fixed
- Eliminated Tag-vs-Trunk `manifest unknown` race condition in `.github/workflows/api-release-prod.yml` with `verify-release-build`, `docker/setup-buildx-action@v3`, and `imagetools inspect` fallback build.
- Added `Microsoft.EntityFrameworkCore.Design` (`PrivateAssets="all"`) to `EduQuest.Api.csproj` so `dotnet ef` design-time tooling works reliably locally, in CI, and in `Dockerfile` builds.

## [0.2.0] - 2026-11-26
### Added
- `Identity` bounded context across Domain, Application, Infrastructure (`identity` schema), and Minimal API (`GoogleAuthEndpoints`, `SessionEndpoints`).
- Hybrid Google OIDC first-login binding with `ImmutableGoogleSubjectBindingRule` and `EffectiveLoginEligibilityPolicy`.
- Live PostgreSQL-backed `PostgresSessionRevocationChecker`, `ServerAuthorizationService`, `ResourcePolicyEvaluator`, and `SecretVaultResolver`.
- Tier 1 Architecture Fitness Tests (`EduQuest.Architecture.Tests`) and Tier 3 PostgreSQL 17 Testcontainers integration suite (`EduQuest.Integration.Tests`).

### Security
- Immediate Zero-Trust session invalidation on `EmergencyDisableUser` and `RevokeUserSessions` enforced at `SessionRevocationValidationMiddleware`.

## [0.1.0] - 2026-11-26
### Added
- `.NET 10.0` / `C# 14.0` Clean Architecture 5-project backend kernel (`EduQuest.Domain`, `EduQuest.Application`, `EduQuest.Infrastructure`, `EduQuest.Migrations`, `EduQuest.Api`).
- Zero-MediatR compile-safe `ApplicationDispatcher` and non-negotiable 6-stage command pipeline / 2-stage query pipeline.
- Partitioned `EduQuestDbContext`, 4 non-overlapping EF Core interceptors, race-safe `PostgresIdempotencyStore`, and `OutboxRepository`.
- Edge security middlewares (`CorrelationIdMiddleware`, `UnderstandableExceptionMiddleware`, `CloudflareRealIpAndJwtMiddleware`, `SessionRevocationValidationMiddleware`) and `/health/live`, `/health/ready`.
- DevSecOps baseline: `dotenvx` pre-commit guard, chiseled multi-stage `Dockerfile` (`api` + `migrator`), least-privilege PostgreSQL schema init, local/staging Compose, atomic deploy/rollback script, and GitHub Actions CI/CD workflows.
