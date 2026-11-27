# Philippines Data Privacy Act (RA 10173 / NPC) Compliance Checklist

- **Lawful Purpose & Proportionality:** Employee PII (`PersonName`, `workEmail`, `startDate`, `endDate`) is processed strictly for internal HR, SaaS seat governance, and offboarding revocation.
- **Data Minimization & Vault Pointers:** External vendor credentials are never stored in PostgreSQL or Google Sheets; only `CredentialVaultReference` pointers are persisted.
- **Accountability & Auditability:** Every administrative read/write mutation records `actorId`, `correlationId`, `clientIpAddress`, and `auditReason` with automated secret redaction (`SecretRedactionAuditInterceptor`).
- **Retention & Non-Destructive Correction:** Financial (`billing.payments`) and notification delivery (`notifications.notification_deliveries`) records are append-only; corrections use compensating entries (`VoidEntry`) rather than deletion.
- **Section Redaction Controls:** Sensitive operational handbook sections can be hidden with descendant cascade and suppressed from ranked search (`DocumentSectionVisibility`).
