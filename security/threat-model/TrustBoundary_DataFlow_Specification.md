# Trust Boundary & Data Flow Specification

1. **Boundary 1 (Internet -> Cloudflare Zero-Trust Edge):** Terminates TLS, enforces Cloudflare Access policy, attaches `Cf-Access-Jwt-Assertion` and `CF-Connecting-IP`.
2. **Boundary 2 (Nginx -> Next.js BFF `apps/web`):** Strips untrusted headers, enforces security headers (`CSP`, `HSTS`, `X-Frame-Options`), proxies `/api/v1/*` with `eq_session_id` cookie mapped to `X-EduQuest-Session-Id`.
3. **Boundary 3 (`apps/web` -> `apps/api`):** Validates Cloudflare JWT + active PostgreSQL session + RBAC permission + `Idempotency-Key`.
4. **Boundary 4 (`apps/api` -> PostgreSQL 17):** Connects as least-privilege `eduquest_app` (DML only on operational tables; append-only `INSERT/SELECT` on `payments`, `notification_deliveries`, `audit_events`).
5. **Boundary 5 (`apps/sheets-legacy` <-> `apps/api`):** Read-only schema contract safety gate (`ThirdPartyLegacyV1` permanently blocked) + lock-guarded Phase 7/8 controlled rehearsal.
