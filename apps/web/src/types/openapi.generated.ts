/* AUTO-GENERATED FROM apps/api/openapi/eduquest-api.v1.json — DO NOT HAND-EDIT */

export interface components {
  readonly schemas: {
    readonly "AnalyzeCrmActivityLogsRequest": {
      readonly "auditFileName": string | null;
      readonly "auditFileBase64": string | null;
      readonly "activityStart": string;
      readonly "activityDays": unknown;
      readonly "planningStart": string;
      readonly "planningEnd": string;
      readonly "lowThreshold"?: unknown;
      readonly "scheduleFileName"?: string | null;
      readonly "scheduleFileBase64"?: string | null;
      readonly "planCompleteConfirmed"?: boolean;
      readonly "excludedDoneBy"?: ReadonlyArray<string> | null;
      readonly "includedDoneBy"?: ReadonlyArray<string> | null;
      readonly "actorPurposes"?: Record<string, string> | null;
      readonly "useZohoBiginLive"?: boolean;
    };
    readonly "AnalyzeUpcomingItinerariesRequest": {
      readonly "fileName": string | null;
      readonly "fileBase64": string | null;
      readonly "startDate": string;
      readonly "endDate": string;
      readonly "excludedOwners"?: ReadonlyArray<string> | null;
      readonly "includedOwners"?: ReadonlyArray<string> | null;
      readonly "actorPurposes"?: Record<string, string> | null;
      readonly "useZohoBiginLive"?: boolean;
    };
    readonly "ApplicationUserCreatedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "email": string;
      readonly "displayName": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "ApplicationUserDetailDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "email": string;
      readonly "displayName": string;
      readonly "status": string;
      readonly "registryDesiredStatus": string;
      readonly "employmentStanding": string;
      readonly "linkedEmployeeId": string | null;
      readonly "credentialVaultRef": string | null;
      readonly "hasGoogleIdentity": boolean;
      readonly "roles": ReadonlyArray<string>;
      readonly "rowVersion": unknown;
      readonly "createdAtUtc": string;
      readonly "updatedAtUtc": string | null;
    };
    readonly "ApplicationUserReactivatedDto": {
      readonly "id": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "ApplicationUserStatus": number;
    readonly "ApplicationUserSummaryDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "email": string;
      readonly "displayName": string;
      readonly "status": string;
      readonly "registryDesiredStatus": string;
      readonly "employmentStanding": string;
      readonly "linkedEmployeeId": string | null;
      readonly "hasGoogleIdentity": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "ApplicationUserSuspendedDto": {
      readonly "id": string;
      readonly "status": string;
      readonly "revokedSessionCount": unknown;
      readonly "rowVersion": unknown;
    };
    readonly "ApplicationUserUpdatedDto": {
      readonly "id": string;
      readonly "displayName": string;
      readonly "linkedEmployeeId": string | null;
      readonly "employmentStanding": string;
      readonly "rowVersion": unknown;
    };
    readonly "AssignHeadRequest": {
      readonly "headEmployeeId": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "AuditChangeDto": {
      readonly "entityType": string;
      readonly "entityId": string;
      readonly "fieldName": string;
      readonly "oldValueJson": string | null;
      readonly "newValueJson": string | null;
    };
    readonly "AuditEventDetailDto": {
      readonly "id": string;
      readonly "commandName": string;
      readonly "actionType": string;
      readonly "actorType": string;
      readonly "actorId": string;
      readonly "resultStatus": string;
      readonly "correlationId": string;
      readonly "idempotencyKey": string;
      readonly "clientIpAddress": string | null;
      readonly "targetEntityType": string | null;
      readonly "targetEntityId": string | null;
      readonly "auditReason": string | null;
      readonly "errorCode": string | null;
      readonly "errorMessage": string | null;
      readonly "occurredAtUtc": string;
      readonly "changes": ReadonlyArray<components['schemas']["AuditChangeDto"]>;
    };
    readonly "AuditEventSummaryDto": {
      readonly "id": string;
      readonly "commandName": string;
      readonly "actionType": string;
      readonly "actorType": string;
      readonly "actorId": string;
      readonly "resultStatus": string;
      readonly "correlationId": string;
      readonly "clientIpAddress": string | null;
      readonly "targetEntityType": string | null;
      readonly "targetEntityId": string | null;
      readonly "auditReason": string | null;
      readonly "errorCode": string | null;
      readonly "occurredAtUtc": string;
      readonly "changes": ReadonlyArray<components['schemas']["AuditChangeDto"]>;
    };
    readonly "AuditResultStatus": number;
    readonly "BillingCycle": number;
    readonly "BillingVerificationStatus": number;
    readonly "ChangeSubscriptionStatusRequest": {
      readonly "newStatus": components['schemas']["SubscriptionStatus"];
      readonly "expectedRowVersion": unknown;
      readonly "auditReason": string;
    };
    readonly "ConnectGoogleChatRequest": {
      readonly "authorizationCode": string;
    };
    readonly "ConnectZohoBiginRequest": {
      readonly "dataCenter": string;
      readonly "authorizationCode": string;
      readonly "redirectUri"?: string | null;
      readonly "isSelfClient"?: boolean;
    };
    readonly "ContractRegistryStatusDto": {
      readonly "contractKey": string;
      readonly "sheetTabName": string;
      readonly "contractVersion": string;
      readonly "expectedFingerprint": string;
      readonly "observedFingerprint": string | null;
      readonly "status": string;
      readonly "evaluatedAtUtc": string;
    };
    readonly "ContractSafetyGateResultDto": {
      readonly "contractKey": string;
      readonly "sheetTabName": string;
      readonly "observedFingerprint": string;
      readonly "expectedFingerprint": string;
      readonly "status": string;
      readonly "safetyVerdict": string;
      readonly "message": string;
    };
    readonly "CreateCrmAutoSendScheduleRequest": {
      readonly "title": string;
      readonly "purposeSummary": string;
      readonly "reportKind": string;
      readonly "sourceKind": string;
      readonly "stagedFileName": string | null;
      readonly "stagedFileBase64": string | null;
      readonly "stagedScheduleFileName": string | null;
      readonly "stagedScheduleFileBase64": string | null;
      readonly "googleSheetId": string | null;
      readonly "googleSheetTabName": string | null;
      readonly "filter": components['schemas']["CrmDistributionFilterSnapshot"];
      readonly "formats": ReadonlyArray<string>;
      readonly "visibilityMode": string;
      readonly "targetSpaceName": string | null;
      readonly "authorizedViewerEmails": ReadonlyArray<string>;
      readonly "selfScopePerRecipientDm": boolean;
      readonly "coverMessageTemplate": string | null;
      readonly "cadence": string;
      readonly "daysOfWeekMask": unknown;
      readonly "localSendTime": string;
      readonly "ianaTimeZone": string;
      readonly "effectiveFromDate": string;
      readonly "effectiveUntilDate"?: string | null;
      readonly "rollingWindowDays"?: unknown;
      readonly "retentionDays"?: unknown;
    };
    readonly "CreateDepartmentRequest": {
      readonly "businessId": string | null;
      readonly "name": string;
      readonly "description": string | null;
      readonly "parentDepartmentId": string | null;
    };
    readonly "CreateEmployeeRequest": {
      readonly "businessId": string | null;
      readonly "firstName": string;
      readonly "middleName": string | null;
      readonly "lastName": string;
      readonly "suffix": string | null;
      readonly "workEmail": string;
      readonly "departmentId": string;
      readonly "jobTitle": string;
      readonly "startDate": string;
      readonly "endDate"?: string | null;
      readonly "initialStatus"?: components['schemas']["EmploymentStatus"];
    };
    readonly "CreateResourcePolicyRequest": {
      readonly "applicationUserId": string;
      readonly "operationCode": string;
      readonly "resourceType": string;
      readonly "resourceIdPattern": string;
      readonly "effect": components['schemas']["PolicyEffect"];
      readonly "auditReason": string;
    };
    readonly "CreateRoleRequest": {
      readonly "code": string;
      readonly "name": string;
      readonly "description": string;
    };
    readonly "CreateServiceAccountRequest": {
      readonly "serviceId": string;
      readonly "accountIdentifier": string;
      readonly "displayLabel": string;
      readonly "isSharedAccount": boolean;
      readonly "password"?: string | null;
    };
    readonly "CreateServiceRequest": {
      readonly "businessId": string | null;
      readonly "name": string;
      readonly "category": string;
      readonly "providerVendor": string | null;
      readonly "portalUrl": string | null;
      readonly "notes": string | null;
    };
    readonly "CreateSubscriptionRequest": {
      readonly "businessId": string | null;
      readonly "serviceId": string;
      readonly "planName": string;
      readonly "cycle": components['schemas']["BillingCycle"];
      readonly "expectedAmount": unknown;
      readonly "currencyCode": string;
    };
    readonly "CreateUserRequest": {
      readonly "businessId": string | null;
      readonly "email": string;
      readonly "displayName": string;
      readonly "linkedEmployeeId": string | null;
      readonly "credentialVaultUri": string | null;
    };
    readonly "CredentialReleaseIssuedDto": {
      readonly "releaseId": string;
      readonly "accessAssignmentId": string;
      readonly "serviceAccountId": string;
      readonly "recipientEmployeeId": string;
      readonly "lifecycleStatus": string;
      readonly "expiresAtUtc": string;
      readonly "portalPath": string;
    };
    readonly "CredentialReleaseNotificationSummaryDto": {
      readonly "channel": string;
      readonly "status": string;
      readonly "attemptNumber": unknown;
      readonly "errorCode": string | null;
      readonly "safeErrorMessage": string | null;
      readonly "externalMessageId": string | null;
      readonly "attemptedAtUtc": string;
    };
    readonly "CredentialReleaseRedeemedResponse": {
      readonly "releaseId": string;
      readonly "accessAssignmentId": string;
      readonly "serviceId": string;
      readonly "serviceName": string;
      readonly "serviceAccountId": string;
      readonly "accountIdentifier": string;
      readonly "serviceAccountDisplayLabel": string;
      readonly "accessRole": string;
      readonly "recipientEmployeeFullName": string;
      readonly "secretValue": string;
      readonly "consumedAtUtc": string;
    };
    readonly "CredentialReleaseRevokedDto": {
      readonly "releaseId": string;
      readonly "lifecycleStatus": string;
      readonly "revokedAtUtc": string | null;
    };
    readonly "CredentialReleaseStatusDto": {
      readonly "releaseId": string;
      readonly "accessAssignmentId": string;
      readonly "serviceId": string;
      readonly "serviceName": string;
      readonly "serviceAccountId": string;
      readonly "accountIdentifier": string;
      readonly "serviceAccountDisplayLabel": string;
      readonly "isSharedAccount": boolean;
      readonly "hasCredentialVaultRef": boolean;
      readonly "recipientEmployeeId": string;
      readonly "recipientEmployeeBusinessId": string;
      readonly "recipientEmployeeFullName": string;
      readonly "accessRole": string;
      readonly "lifecycleStatus": string;
      readonly "issuedByActorId": string;
      readonly "createdAtUtc": string;
      readonly "expiresAtUtc": string;
      readonly "consumedAtUtc": string | null;
      readonly "revokedAtUtc": string | null;
      readonly "revocationReason": string | null;
      readonly "canCurrentActorRedeem": boolean;
      readonly "latestChatDelivery": null | components['schemas']["CredentialReleaseNotificationSummaryDto"];
    };
    readonly "CrmActivityReportDto": {
      readonly "auditSourceLabel": string;
      readonly "scheduleSourceLabel": string | null;
      readonly "planProvided": boolean;
      readonly "planCompleteConfirmed": boolean;
      readonly "activityStart": string;
      readonly "activityEnd": string;
      readonly "activityDays": unknown;
      readonly "planningStart": string;
      readonly "planningEnd": string;
      readonly "gapStart": string;
      readonly "lowThreshold": unknown;
      readonly "targetStageLabel": string;
      readonly "originalAuditRows": unknown;
      readonly "excludedAuditRows": unknown;
      readonly "analyzedAuditRows": unknown;
      readonly "unattributedAuditRows": unknown;
      readonly "excludedPlanRows": unknown;
      readonly "peopleAnalyzedCount": unknown;
      readonly "periodLoggedActionsCount": unknown;
      readonly "periodActivityChangesCount": unknown;
      readonly "totalDistinctTalkKpiCount": unknown;
      readonly "peopleToReviewCount": unknown;
      readonly "actors": ReadonlyArray<components['schemas']["CrmActorSummaryDto"]>;
      readonly "periodEvents": ReadonlyArray<components['schemas']["CrmTaggedAuditEventDto"]>;
      readonly "qualifiedPlans": ReadonlyArray<components['schemas']["CrmPlannedItemDto"]>;
      readonly "dataChecks": ReadonlyArray<components['schemas']["CrmDataCheckIssueDto"]>;
      readonly "generatedAtUtc": string;
      readonly "discoveredActors"?: ReadonlyArray<components['schemas']["CrmDiscoveredActorDto"]> | null;
    };
    readonly "CrmActorSummaryDto": {
      readonly "personName": string;
      readonly "allSourceEvents": unknown;
      readonly "periodEvents": unknown;
      readonly "activityChanges": unknown;
      readonly "distinctTalkKpi": unknown;
      readonly "meetingEvents": unknown;
      readonly "callEvents": unknown;
      readonly "taskEvents": unknown;
      readonly "noteEvents": unknown;
      readonly "emailEvents": unknown;
      readonly "pipelineEvents": unknown;
      readonly "otherEvents": unknown;
      readonly "addedCount": unknown;
      readonly "updatedCount": unknown;
      readonly "deletedCount": unknown;
      readonly "repeatExtras": unknown;
      readonly "adminExportEvents": unknown;
      readonly "activeDatesCount": unknown;
      readonly "distinctRecordsCount": unknown;
      readonly "distinctAccountsCount": unknown;
      readonly "latestEditLabel": string | null;
      readonly "activityReviewStatus": string;
      readonly "talkKpiStatus": string;
      readonly "planningReviewStatus": string;
      readonly "plannedCount": unknown;
      readonly "plannedMeetings": unknown;
      readonly "plannedVisits": unknown;
      readonly "plannedCalls": unknown;
      readonly "plannedTasks": unknown;
      readonly "plannedOther": unknown;
      readonly "plannedDatesCount": unknown;
      readonly "plannedLateWindowCount": unknown;
      readonly "latestPlanLabel": string | null;
    };
    readonly "CrmAutoSendScheduleDto": {
      readonly "id": string;
      readonly "scheduleBusinessId": string;
      readonly "title": string;
      readonly "purposeSummary": string;
      readonly "reportKind": string;
      readonly "sourceKind": string;
      readonly "stagedFileName": string | null;
      readonly "googleSheetId": string | null;
      readonly "googleSheetTabName": string | null;
      readonly "formats": ReadonlyArray<string>;
      readonly "visibilityMode": string;
      readonly "targetSpaceName": string | null;
      readonly "authorizedViewerEmails": ReadonlyArray<string>;
      readonly "selfScopePerRecipientDm": boolean;
      readonly "cadence": string;
      readonly "daysOfWeekMask": unknown;
      readonly "localSendTime": string;
      readonly "ianaTimeZone": string;
      readonly "effectiveFromDate": string;
      readonly "effectiveUntilDate": string | null;
      readonly "rollingWindowDays": unknown;
      readonly "retentionDays": unknown;
      readonly "nextRunAtUtc": string | null;
      readonly "upcomingRunsUtc": ReadonlyArray<string>;
      readonly "lastRunAtUtc": string | null;
      readonly "lastRunStatus": string | null;
      readonly "status": string;
      readonly "ownerChatConnected": boolean;
      readonly "ownerChatStatus": string;
      readonly "createdAtUtc": string;
    };
    readonly "CrmDataCheckIssueDto": {
      readonly "level": string;
      readonly "source": string;
      readonly "recordNumber": string;
      readonly "field": string;
      readonly "observedValue": string;
      readonly "whatNeedsReview": string;
      readonly "suggestedNextStep": string;
    };
    readonly "CrmDiscoveredActorDto": {
      readonly "crmName": string;
      readonly "isIncluded": boolean;
      readonly "purposeTag": string;
      readonly "matchedEmployeeId": string | null;
      readonly "employeeBusinessId": string | null;
      readonly "matchedWorkEmail": string | null;
      readonly "departmentName": string | null;
      readonly "hasGoogleChatIdentity": boolean;
      readonly "metricCount": unknown;
    };
    readonly "CrmDistributionFilterSnapshot": {
      readonly "startDate": string | null;
      readonly "endDate": string | null;
      readonly "activityStart": string | null;
      readonly "activityDays": unknown | null;
      readonly "planningStart": string | null;
      readonly "planningEnd": string | null;
      readonly "lowThreshold": unknown;
      readonly "planCompleteConfirmed": boolean;
      readonly "includedActors": ReadonlyArray<string>;
      readonly "excludedActors": ReadonlyArray<string>;
      readonly "actorPurposes": Record<string, string>;
    };
    readonly "CrmPlannedItemDto": {
      readonly "sourceRow": unknown;
      readonly "owner": string;
      readonly "activityKind": string;
      readonly "subject": string;
      readonly "status": string;
      readonly "scheduledAtLabel": string;
      readonly "relatedTo": string;
      readonly "assessment": string;
    };
    readonly "CrmReportDeliveryDto": {
      readonly "id": string;
      readonly "deliveryBusinessId": string;
      readonly "scheduleId": string | null;
      readonly "senderDisplayName": string;
      readonly "senderEmail": string;
      readonly "reportKind": string;
      readonly "title": string;
      readonly "purposeSummary": string;
      readonly "windowLabel": string;
      readonly "includedActors": ReadonlyArray<string>;
      readonly "visibilityMode": string;
      readonly "targetSpaceName": string | null;
      readonly "googleChatMessageName": string | null;
      readonly "deliveryStatus": string;
      readonly "failureDetail": string | null;
      readonly "primaryFileName": string;
      readonly "availableFormats": ReadonlyArray<string>;
      readonly "expiresAtUtc": string;
      readonly "createdAtUtc": string;
      readonly "viewerGrants": ReadonlyArray<components['schemas']["CrmViewerGrantDto"]>;
    };
    readonly "CrmSharedReportDetailDto": {
      readonly "deliveryId": string;
      readonly "deliveryBusinessId": string;
      readonly "title": string;
      readonly "purposeSummary": string;
      readonly "windowLabel": string;
      readonly "senderDisplayName": string;
      readonly "senderEmail": string;
      readonly "reportKind": string;
      readonly "includedActors": ReadonlyArray<string>;
      readonly "reportSummaryJson": string;
      readonly "primaryFileName": string;
      readonly "availableFormats": ReadonlyArray<string>;
      readonly "expiresAtUtc": string;
      readonly "createdAtUtc": string;
      readonly "isExpired": boolean;
      readonly "viewerGrants": ReadonlyArray<components['schemas']["CrmViewerGrantDto"]>;
    };
    readonly "CrmSpaceViewerAlignmentDto": {
      readonly "spaceId": string;
      readonly "totalHumanMembers": unknown;
      readonly "matchedMembers": ReadonlyArray<string>;
      readonly "unlistedMembers": ReadonlyArray<string>;
    };
    readonly "CrmTaggedAuditEventDto": {
      readonly "sourceRow": unknown;
      readonly "doneBy": string;
      readonly "auditedTimeLabel": string;
      readonly "action": string;
      readonly "actionGroup": string;
      readonly "module": string;
      readonly "activityGroup": string;
      readonly "recordName": string;
      readonly "relatedModule": string;
      readonly "relatedName": string;
      readonly "accountName": string;
      readonly "pipeline": string;
      readonly "isCoreActivity": boolean;
      readonly "isRepeatExtra": boolean;
      readonly "talkKpiStatus": string;
    };
    readonly "CrmViewerGrantDto": {
      readonly "grantId": string;
      readonly "normalizedEmail": string;
      readonly "dmSpaceName": string | null;
      readonly "deliveryStatus": string;
      readonly "firstViewedAtUtc": string | null;
      readonly "lastDownloadedAtUtc": string | null;
      readonly "downloadCount": unknown;
    };
    readonly "CurrentSessionDetails": {
      readonly "sessionId": string;
      readonly "userId": string;
      readonly "userBusinessId": string;
      readonly "email": string;
      readonly "displayName": string;
      readonly "userStatus": string;
      readonly "issuedAtUtc": string;
      readonly "expiresAtUtc": string;
      readonly "roles": ReadonlyArray<string>;
      readonly "permissions": ReadonlyArray<string>;
    };
    readonly "CursorPageOfApplicationUserSummaryDto": {
      readonly "items": ReadonlyArray<components['schemas']["ApplicationUserSummaryDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfAuditEventSummaryDto": {
      readonly "items": ReadonlyArray<components['schemas']["AuditEventSummaryDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfDataQualityExceptionDto": {
      readonly "items": ReadonlyArray<components['schemas']["DataQualityExceptionDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfDepartmentDto": {
      readonly "items": ReadonlyArray<components['schemas']["DepartmentDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfEmployeeListItemDto": {
      readonly "items": ReadonlyArray<components['schemas']["EmployeeListItemDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfNotificationItemDto": {
      readonly "items": ReadonlyArray<components['schemas']["NotificationItemDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfPaymentLedgerItemDto": {
      readonly "items": ReadonlyArray<components['schemas']["PaymentLedgerItemDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfResourcePolicyDto": {
      readonly "items": ReadonlyArray<components['schemas']["ResourcePolicyDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "CursorPageOfServiceDto": {
      readonly "items": ReadonlyArray<components['schemas']["ServiceDto"]>;
      readonly "nextCursor": string | null;
      readonly "hasMore": boolean;
    };
    readonly "DataQualityExceptionDto": {
      readonly "id": string;
      readonly "migrationRunId": string | null;
      readonly "ruleCode": string;
      readonly "severity": string;
      readonly "sourceSheetName": string;
      readonly "sourceRowNumber": unknown;
      readonly "sourceBusinessKey": string | null;
      readonly "fieldName": string;
      readonly "description": string;
      readonly "isBlocking": boolean;
      readonly "disposition": string;
      readonly "resolutionNotes": string | null;
      readonly "resolvedAtUtc": string | null;
      readonly "rowVersion": unknown;
    };
    readonly "DataQualityProfileResultDto": {
      readonly "totalFindingsRecorded": unknown;
      readonly "blockingCount": unknown;
      readonly "warningCount": unknown;
      readonly "gateVerdict": string;
    };
    readonly "DeadLetterOutboxItemDto": {
      readonly "id": string;
      readonly "eventType": string;
      readonly "payloadJson": string;
      readonly "correlationId": string;
      readonly "attemptCount": unknown;
      readonly "lastError": string | null;
      readonly "occurredAtUtc": string;
      readonly "deadLetteredAtUtc": string;
    };
    readonly "DepartmentCreatedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "name": string;
      readonly "rowVersion": unknown;
    };
    readonly "DepartmentDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "name": string;
      readonly "description": string | null;
      readonly "status": string;
      readonly "parentDepartmentId": string | null;
      readonly "headEmployeeId": string | null;
      readonly "headEmployeeName": string | null;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "DepartmentHeadAssignedDto": {
      readonly "departmentId": string;
      readonly "headEmployeeId": string;
      readonly "rowVersion": unknown;
    };
    readonly "DepartmentHeadClearedDto": {
      readonly "departmentId": string;
      readonly "rowVersion": unknown;
    };
    readonly "DepartmentStatus": number;
    readonly "DepartmentUpdatedDto": {
      readonly "id": string;
      readonly "name": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "DismissNotificationRequest": {
      readonly "expectedRowVersion": unknown;
    };
    readonly "DispatchNotificationRequest": {
      readonly "deduplicationKey": string;
      readonly "ruleCode": string | null;
      readonly "triggerType": components['schemas']["NotificationTriggerType"];
      readonly "severity": components['schemas']["NotificationSeverity"];
      readonly "recipientScope": string;
      readonly "title": string;
      readonly "message": string;
      readonly "subjectEntityType": string;
      readonly "subjectEntityId": string;
      readonly "actionRoute": string;
    };
    readonly "DuplicatePersonResolvedDto": {
      readonly "employeeId": string;
      readonly "duplicateReviewStatus": string;
      readonly "employmentStatus": string;
      readonly "rowVersion": unknown;
    };
    readonly "DuplicateReviewStatus": number;
    readonly "EmergencyDisableResultDto": {
      readonly "targetUserId": string;
      readonly "newStatus": string;
      readonly "revokedSessionCount": unknown;
      readonly "disabledAtUtc": string;
    };
    readonly "Employee360EntitlementsSummaryDto": {
      readonly "activeAssignmentCount": unknown;
      readonly "pendingOffboardingCount": unknown;
      readonly "assignments": ReadonlyArray<components['schemas']["EmployeeServiceAccessItemDto"]>;
    };
    readonly "Employee360LinkedAccountDto": {
      readonly "applicationUserId": string;
      readonly "userBusinessId": string;
      readonly "normalizedEmail": string;
      readonly "userStatus": string;
      readonly "registryDesiredStatus": string;
      readonly "employmentStanding": string;
      readonly "hasGoogleIdentityBound": boolean;
      readonly "activeSessionCount": unknown;
    };
    readonly "Employee360ProfileDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "firstName": string;
      readonly "middleName": string | null;
      readonly "lastName": string;
      readonly "suffix": string | null;
      readonly "derivedFullName": string;
      readonly "workEmail": string;
      readonly "departmentId": string;
      readonly "departmentBusinessId": string;
      readonly "departmentName": string;
      readonly "isDepartmentHead": boolean;
      readonly "jobTitle": string;
      readonly "status": string;
      readonly "startDate": string;
      readonly "endDate": string | null;
      readonly "duplicateReviewStatus": string;
      readonly "potentialDuplicateOfEmployeeId": string | null;
      readonly "rowVersion": unknown;
      readonly "linkedIdentityAccount": null | components['schemas']["Employee360LinkedAccountDto"];
      readonly "entitlements"?: null | components['schemas']["Employee360EntitlementsSummaryDto"];
    };
    readonly "EmployeeAccessGrantedDto": {
      readonly "assignmentId": string;
      readonly "serviceId": string;
      readonly "serviceAccountId": string;
      readonly "employeeId": string;
      readonly "accessRole": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeAccessRemovedDto": {
      readonly "assignmentId": string;
      readonly "serviceId": string;
      readonly "serviceAccountId": string;
      readonly "employeeId": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeAccessStatus": number;
    readonly "EmployeeChatIdentityDto": {
      readonly "id": string;
      readonly "employeeId": string;
      readonly "googleChatUserResourceName": string;
      readonly "directMessageSpaceName": string | null;
      readonly "resolutionSource": string;
      readonly "verifiedAtUtc": string;
      readonly "createdAtUtc": string;
      readonly "updatedAtUtc": string | null;
    };
    readonly "EmployeeCreatedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "derivedFullName": string;
      readonly "duplicateReviewStatus": string;
      readonly "potentialDuplicateOfEmployeeId": string | null;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeDepartmentUpdatedDto": {
      readonly "employeeId": string;
      readonly "departmentId": string;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeListItemDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "derivedFullName": string;
      readonly "workEmail": string;
      readonly "departmentId": string;
      readonly "departmentName": string;
      readonly "jobTitle": string;
      readonly "status": string;
      readonly "duplicateReviewStatus": string;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "EmployeeProfileUpdatedDto": {
      readonly "id": string;
      readonly "fullName": string;
      readonly "workEmail": string;
      readonly "jobTitle": string;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeServiceAccessItemDto": {
      readonly "assignmentId": string;
      readonly "serviceId": string;
      readonly "serviceBusinessId": string;
      readonly "serviceName": string;
      readonly "serviceAccountId": string;
      readonly "accountIdentifier": string;
      readonly "isSharedAccount": boolean;
      readonly "externalAccountStatus": string;
      readonly "accessRole": string;
      readonly "status": string;
      readonly "grantedAtUtc": string;
      readonly "rowVersion": unknown;
    };
    readonly "EmployeeStatusUpdatedDto": {
      readonly "employeeId": string;
      readonly "newStatus": string;
      readonly "endDate": string | null;
      readonly "rowVersion": unknown;
    };
    readonly "EmploymentStatus": number;
    readonly "ExecuteControlledCutoverRequest": {
      readonly "workbookId": string;
      readonly "contractKey": string;
      readonly "manifestHash": string;
      readonly "auditReason": string;
    };
    readonly "ExecuteRehearsalRequest": {
      readonly "workbookId": string;
      readonly "contractKey": string;
      readonly "manifestHash": string;
      readonly "isDryRun": boolean;
      readonly "sourceRowCount": unknown;
      readonly "stagedValidCount": unknown;
      readonly "quarantinedExceptionCount": unknown;
      readonly "skippedEmptyCount": unknown;
      readonly "provenanceSample": ReadonlyArray<components['schemas']["ProvenanceInputDto"]> | null;
    };
    readonly "ExportCrmActivityLogsRequest": {
      readonly "auditFileName": string | null;
      readonly "auditFileBase64": string | null;
      readonly "activityStart": string;
      readonly "activityDays": unknown;
      readonly "planningStart": string;
      readonly "planningEnd": string;
      readonly "format": string;
      readonly "lowThreshold"?: unknown;
      readonly "scheduleFileName"?: string | null;
      readonly "scheduleFileBase64"?: string | null;
      readonly "planCompleteConfirmed"?: boolean;
      readonly "excludedDoneBy"?: ReadonlyArray<string> | null;
      readonly "selectedPerson"?: string | null;
      readonly "includedDoneBy"?: ReadonlyArray<string> | null;
      readonly "actorPurposes"?: Record<string, string> | null;
      readonly "useZohoBiginLive"?: boolean;
    };
    readonly "ExportSummarySheetRequest": {
      readonly "reportKey": string;
      readonly "targetSpreadsheetId": string | null;
      readonly "dryRun": boolean;
    };
    readonly "ExportUpcomingItinerariesRequest": {
      readonly "fileName": string | null;
      readonly "fileBase64": string | null;
      readonly "startDate": string;
      readonly "endDate": string;
      readonly "format": string;
      readonly "excludedOwners"?: ReadonlyArray<string> | null;
      readonly "includedOwners"?: ReadonlyArray<string> | null;
      readonly "actorPurposes"?: Record<string, string> | null;
      readonly "useZohoBiginLive"?: boolean;
    };
    readonly "ExternalAccountStatus": number;
    readonly "ExternalAccountStatusUpdatedDto": {
      readonly "serviceAccountId": string;
      readonly "externalStatus": string;
      readonly "isSharedAccount": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "FieldRestoreDiffItem": {
      readonly "fieldName": string;
      readonly "targetValueJson": string | null;
      readonly "currentLiveValueJson": string | null;
      readonly "expectedLiveValueJson": string | null;
      readonly "status": components['schemas']["FieldRestoreDiffStatus"];
    };
    readonly "FieldRestoreDiffStatus": number;
    readonly "ForwardCrmReportToChatRequest": {
      readonly "reportKind": string;
      readonly "title": string;
      readonly "purposeSummary": string;
      readonly "primaryFileName": string | null;
      readonly "primaryFileBase64": string | null;
      readonly "scheduleFileName": string | null;
      readonly "scheduleFileBase64": string | null;
      readonly "filter": components['schemas']["CrmDistributionFilterSnapshot"];
      readonly "formats": ReadonlyArray<string>;
      readonly "visibilityMode": string;
      readonly "targetSpaceName": string | null;
      readonly "authorizedViewerEmails": ReadonlyArray<string>;
      readonly "selfScopePerRecipientDm"?: boolean;
      readonly "coverMessage"?: string | null;
      readonly "retentionDays"?: unknown;
      readonly "useZohoBiginLive"?: boolean;
    };
    readonly "FutureDueSweepResultDto": {
      readonly "evaluatedDate": string;
      readonly "subscriptionsInspected": unknown;
      readonly "notificationsCreated": unknown;
      readonly "deduplicatedSkips": unknown;
    };
    readonly "GoogleChatConnectionStatusDto": {
      readonly "isEnabled": boolean;
      readonly "isConnected": boolean;
      readonly "status": string;
      readonly "googleEmail": string | null;
      readonly "grantedScopes": ReadonlyArray<string>;
      readonly "connectedAtUtc": string | null;
      readonly "accessTokenExpiresAtUtc": string | null;
    };
    readonly "GoogleChatDisconnectedDto": {
      readonly "wasConnected": boolean;
      readonly "processedAtUtc": string;
    };
    readonly "GoogleChatMessageDto": {
      readonly "messageName": string;
      readonly "senderName": string;
      readonly "senderDisplayName": string;
      readonly "text": string;
      readonly "createTimeUtc": string;
      readonly "threadName": string | null;
    };
    readonly "GoogleChatMessagesPageDto": {
      readonly "spaceId": string;
      readonly "messages": ReadonlyArray<components['schemas']["GoogleChatMessageDto"]>;
      readonly "nextPageToken": string | null;
    };
    readonly "GoogleChatReadStateDto": {
      readonly "spaceId": string;
      readonly "lastReadTimeUtc": string;
    };
    readonly "GoogleChatSpaceDto": {
      readonly "spaceId": string;
      readonly "spaceName": string;
      readonly "displayName": string;
      readonly "spaceType": string;
      readonly "hasUnread": boolean;
      readonly "lastActiveTimeUtc": string | null;
      readonly "lastReadTimeUtc": string | null;
      readonly "counterpartyUserResourceName"?: string | null;
    };
    readonly "GoogleChatSpacesPageDto": {
      readonly "spaces": ReadonlyArray<components['schemas']["GoogleChatSpaceDto"]>;
      readonly "unreadSpaceCount": unknown;
      readonly "nextPageToken": string | null;
    };
    readonly "GoogleLoginSessionDto": {
      readonly "sessionId": string;
      readonly "userId": string;
      readonly "userBusinessId": string;
      readonly "email": string;
      readonly "expiresAtUtc": string;
      readonly "wasFirstTimeBind": boolean;
    };
    readonly "GoogleTokenRequest": {
      readonly "idToken": string;
    };
    readonly "GrantEmployeeAccessRequest": {
      readonly "serviceAccountId": string;
      readonly "employeeId": string;
      readonly "accessRole": string;
    };
    readonly "HealthStatusResponse": {
      readonly "status": string;
      readonly "version": string;
      readonly "commitSha": string;
      readonly "informationalVersion": string;
      readonly "timestampUtc": string;
    };
    readonly "HiddenSectionDto": {
      readonly "id": string;
      readonly "documentKey": string;
      readonly "sectionPath": string;
      readonly "headingTitle": string;
      readonly "hiddenReason": string | null;
      readonly "hiddenByActorId": string | null;
      readonly "hiddenAtUtc": string | null;
      readonly "rowVersion": unknown;
    };
    readonly "HideHeadingSectionsResultDto": {
      readonly "documentKey": string;
      readonly "normalizedRootHiddenPaths": ReadonlyArray<string>;
      readonly "cascadedDescendantPaths": ReadonlyArray<string>;
    };
    readonly "HideSectionSelection": {
      readonly "sectionPath": string;
      readonly "headingTitle": string;
    };
    readonly "HideSectionsRequest": {
      readonly "documentKey": string;
      readonly "selections": ReadonlyArray<components['schemas']["HideSectionSelection"]>;
      readonly "auditReason": string;
    };
    readonly "InspectSpaceViewerAlignmentRequest": {
      readonly "allowlistedEmails": ReadonlyArray<string>;
    };
    readonly "InventoryRequest": {
      readonly "workbookId": string;
      readonly "tabs": ReadonlyArray<components['schemas']["WorkbookTabInventoryInput"]>;
    };
    readonly "IssueCredentialReleaseRequest": {
      readonly "expiresInMinutes"?: unknown | null;
      readonly "secretVersionReference"?: string | null;
    };
    readonly "LoginRegistrySheetEntry": {
      readonly "userBusinessId": string;
      readonly "email": string;
      readonly "desiredEnabled": boolean;
    };
    readonly "LoginRegistrySyncHealthDto": {
      readonly "trackedShadowRowCount": unknown;
      readonly "lastObservedAtUtc": string | null;
      readonly "status": string;
    };
    readonly "LoginRegistrySyncResultDto": {
      readonly "mode": string;
      readonly "observedRows": unknown;
      readonly "updatedShadowRows": unknown;
      readonly "updatedUsers": unknown;
      readonly "revokedSessions": unknown;
      readonly "completedAtUtc": string;
    };
    readonly "MarkAllNotificationsReadDto": {
      readonly "updatedCount": unknown;
      readonly "markedAtUtc": string;
    };
    readonly "MarkGoogleChatSpaceReadRequest": {
      readonly "readTimeUtc"?: string | null;
    };
    readonly "MarkReadRequest": {
      readonly "dismiss": boolean;
      readonly "expectedRowVersion": unknown;
    };
    readonly "MigrationReconciliationScorecardDto": {
      readonly "runId": string;
      readonly "workbookId": string;
      readonly "manifestHash": string;
      readonly "isDryRun": boolean;
      readonly "sourceRowCount": unknown;
      readonly "stagedValidCount": unknown;
      readonly "quarantinedExceptionCount": unknown;
      readonly "skippedEmptyCount": unknown;
      readonly "unresolvedBlockingCount": unknown;
      readonly "isCountEquationBalanced": boolean;
      readonly "status": string;
      readonly "summaryNotes": string;
      readonly "startedAtUtc": string;
      readonly "completedAtUtc": string;
    };
    readonly "NotificationDismissedDto": {
      readonly "notificationId": string;
      readonly "isRead": boolean;
      readonly "isDismissed": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "NotificationDispatchedDto": {
      readonly "notificationId": string | null;
      readonly "deduplicationKey": string;
      readonly "wasDeduplicated": boolean;
    };
    readonly "NotificationInboxPageDto": {
      readonly "page": components['schemas']["CursorPageOfNotificationItemDto"];
      readonly "unreadCount": unknown;
    };
    readonly "NotificationItemDto": {
      readonly "id": string;
      readonly "deduplicationKey": string;
      readonly "ruleCode": string | null;
      readonly "triggerType": string;
      readonly "severity": string;
      readonly "recipientScope": string;
      readonly "title": string;
      readonly "message": string;
      readonly "subjectEntityType": string;
      readonly "subjectEntityId": string;
      readonly "actionRoute": string;
      readonly "isRead": boolean;
      readonly "readAtUtc": string | null;
      readonly "occurredAtUtc": string;
      readonly "rowVersion": unknown;
    };
    readonly "NotificationReadDto": {
      readonly "notificationId": string;
      readonly "isRead": boolean;
      readonly "isDismissed": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "NotificationRuleDto": {
      readonly "id": string;
      readonly "code": string;
      readonly "name": string;
      readonly "triggerType": string;
      readonly "leadDays": unknown | null;
      readonly "severity": string;
      readonly "targetRoleOrScope": string;
      readonly "isEnabled": boolean;
      readonly "description": string | null;
      readonly "rowVersion": unknown;
    };
    readonly "NotificationSeverity": number;
    readonly "NotificationTriggerType": number;
    readonly "OutboxReplayedDto": {
      readonly "outboxMessageId": string;
      readonly "priorReplayCount": unknown;
      readonly "requeuedAtUtc": string;
    };
    readonly "OverviewDashboardDto": {
      readonly "activeDepartmentCount": unknown;
      readonly "activeEmployeeCount": unknown;
      readonly "activeServiceCount": unknown;
      readonly "upcomingDueSubscriptionCount": unknown;
      readonly "overdueSubscriptionCount": unknown;
      readonly "unverifiedSubscriptionCount": unknown;
      readonly "offboardedEmployeesWithPendingAccessCount": unknown;
      readonly "unverifiedServiceAccountCount": unknown;
      readonly "unreadNotificationCount": unknown;
      readonly "loginRegistrySyncStatus": string;
      readonly "lastLoginRegistrySyncAtUtc": string | null;
      readonly "urgentSubscriptions": ReadonlyArray<components['schemas']["SubscriptionDueSummaryDto"]>;
    };
    readonly "PaymentDueItemDto": {
      readonly "subscriptionId": string;
      readonly "businessId": string;
      readonly "serviceName": string;
      readonly "planName": string;
      readonly "amount": unknown;
      readonly "currencyCode": string;
      readonly "dueDate": string;
      readonly "daysUntilDue": unknown;
      readonly "isPaid": boolean;
      readonly "nextAction": string;
      readonly "requestStatus": string | null;
      readonly "requestReason": string | null;
    };
    readonly "PaymentLedgerItemDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "subscriptionId": string;
      readonly "subscriptionBusinessId": string;
      readonly "amount": unknown;
      readonly "currencyCode": string;
      readonly "periodStartDate": string;
      readonly "periodEndDate": string;
      readonly "paidOnDate": string;
      readonly "paymentMethod": string;
      readonly "referenceNumber": string | null;
      readonly "entryStatus": string;
      readonly "voidedPaymentId": string | null;
      readonly "voidReason": string | null;
      readonly "recordedAtUtc": string;
      readonly "recordedByActorId": string;
    };
    readonly "PaymentRecordedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "subscriptionId": string;
      readonly "amount": unknown;
      readonly "currencyCode": string;
      readonly "paidOnDate": string;
      readonly "entryStatus": string;
      readonly "rowVersion": unknown;
    };
    readonly "PaymentStatus": number;
    readonly "PaymentVoidedDto": {
      readonly "voidEntryId": string;
      readonly "voidBusinessId": string;
      readonly "originalPaymentId": string;
      readonly "offsettingAmount": unknown;
      readonly "currencyCode": string;
      readonly "entryStatus": string;
    };
    readonly "PaymentsDueDto": {
      readonly "asOfDate": string;
      readonly "items": ReadonlyArray<components['schemas']["PaymentDueItemDto"]>;
      readonly "totals": ReadonlyArray<components['schemas']["PaymentsDueTotalDto"]>;
    };
    readonly "PaymentsDueTotalDto": {
      readonly "currencyCode": string;
      readonly "amount": unknown;
    };
    readonly "PermissionSummaryDto": {
      readonly "id": string;
      readonly "code": string;
      readonly "module": string;
      readonly "description": string;
    };
    readonly "PolicyEffect": number;
    readonly "ProblemDetails": {
      readonly "type"?: string | null;
      readonly "title"?: string | null;
      readonly "status"?: unknown | null;
      readonly "detail"?: string | null;
      readonly "instance"?: string | null;
    };
    readonly "ProvenanceInputDto": {
      readonly "sourceSheetName": string;
      readonly "sourceRowNumber": unknown;
      readonly "sourceRowHash": string;
      readonly "targetEntityType": string;
      readonly "targetBusinessId": string;
    };
    readonly "ProviderVerificationRecordedDto": {
      readonly "serviceAccountId": string;
      readonly "verificationStatus": string;
      readonly "externalStatus": string;
      readonly "verifiedAtUtc": string;
      readonly "rowVersion": unknown;
    };
    readonly "ProviderVerificationStatus": number;
    readonly "PurchaseRequestDetailsDto": {
      readonly "subscriptionId": string;
      readonly "categoryName": string | null;
      readonly "supplierName": string | null;
      readonly "supplierAddress": string | null;
      readonly "vatStatus": string;
      readonly "reminderDays": unknown | null;
      readonly "requestDays": unknown | null;
      readonly "createAutomatically": boolean;
      readonly "isSendingEnabled": boolean;
      readonly "suggestedSupplierName": string | null;
      readonly "missingItems": ReadonlyArray<string>;
      readonly "canPreview": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "PurchaseRequestDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "subscriptionId": string;
      readonly "dueDate": string;
      readonly "reference": string;
      readonly "amount": unknown;
      readonly "currencyCode": string;
      readonly "status": string;
      readonly "statusReason": string | null;
      readonly "zohoRequestNumber": string | null;
      readonly "nextAttemptAtUtc": string | null;
      readonly "canRetry": boolean;
      readonly "rowVersion": unknown;
      readonly "createdByActorId": string;
      readonly "createdByDisplayName": string;
      readonly "createdAtUtc": string;
    };
    readonly "PurchaseRequestRetriedDto": {
      readonly "id": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "QualityDisposition": number;
    readonly "QualityExceptionInput": {
      readonly "ruleCode": string;
      readonly "severity": string;
      readonly "sourceSheetName": string;
      readonly "sourceRowNumber": unknown;
      readonly "sourceBusinessKey": string | null;
      readonly "fieldName": string;
      readonly "description": string;
      readonly "isBlocking": boolean;
    };
    readonly "QualityProfilerRequest": {
      readonly "migrationRunId": string | null;
      readonly "findings": ReadonlyArray<components['schemas']["QualityExceptionInput"]>;
    };
    readonly "RankedSearchHitDto": {
      readonly "domainCategory": string;
      readonly "entityType": string;
      readonly "entityId": string;
      readonly "businessId": string;
      readonly "title": string;
      readonly "subtitle": string;
      readonly "routePath": string;
      readonly "matchTier": unknown;
      readonly "rankScore": unknown;
    };
    readonly "RankedSearchResultDto": {
      readonly "queryText": string;
      readonly "returnedCount": unknown;
      readonly "hits": ReadonlyArray<components['schemas']["RankedSearchHitDto"]>;
    };
    readonly "ReactivateUserRequest": {
      readonly "expectedRowVersion": unknown;
      readonly "auditReason": string;
    };
    readonly "ReasonRequest": {
      readonly "auditReason": string;
    };
    readonly "RebindGoogleIdentityResultDto": {
      readonly "userId": string;
      readonly "newGoogleSubject": string;
      readonly "revokedSessionsCount": unknown;
      readonly "reboundAtUtc": string;
    };
    readonly "RebindGoogleRequest": {
      readonly "newGoogleSubject": string;
      readonly "verifiedEmail": string;
      readonly "auditReason": string;
    };
    readonly "RecordGoogleChatOnboardingEventRequest": {
      readonly "employeeWorkEmail": string;
      readonly "googleChatUserResourceName": string;
      readonly "directMessageSpaceName": string;
    };
    readonly "RecordPaymentRequest": {
      readonly "businessId": string | null;
      readonly "subscriptionId": string;
      readonly "amount": unknown;
      readonly "currencyCode": string;
      readonly "periodStartDate": string;
      readonly "periodEndDate": string;
      readonly "paidOnDate": string;
      readonly "paymentMethod": string;
      readonly "referenceNumber": string | null;
    };
    readonly "RecordProviderVerificationRequest": {
      readonly "verificationStatus": components['schemas']["ProviderVerificationStatus"];
      readonly "verificationNotes": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "RecordVersionDiffDto": {
      readonly "targetVersionId": string;
      readonly "entityType": string;
      readonly "entityId": string;
      readonly "targetVersionNumber": unknown;
      readonly "currentLiveRowVersion": unknown;
      readonly "currentLiveSnapshotJson": string;
      readonly "hasBlockingConflicts": boolean;
      readonly "fieldDiffs": ReadonlyArray<components['schemas']["FieldRestoreDiffItem"]>;
    };
    readonly "RecordVersionSummaryDto": {
      readonly "id": string;
      readonly "entityType": string;
      readonly "entityId": string;
      readonly "versionNumber": unknown;
      readonly "entityRowVersion": unknown;
      readonly "sourceAuditEventId": string;
      readonly "capturedByActorId": string;
      readonly "capturedAtUtc": string;
    };
    readonly "RemoveEmployeeAccessRequest": {
      readonly "auditReason": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "ReplayOutboxRequest": {
      readonly "auditReason": string;
    };
    readonly "ReportKpiItem": {
      readonly "label": string;
      readonly "value": string;
      readonly "detail"?: string | null;
    };
    readonly "ReportPreviewDto": {
      readonly "reportKey": string;
      readonly "title": string;
      readonly "subtitle": string;
      readonly "periodLabel": string;
      readonly "primaryRowCount": unknown;
      readonly "sectionCount": unknown;
      readonly "kpis": ReadonlyArray<components['schemas']["ReportKpiItem"]>;
      readonly "generatedAtUtc": string;
    };
    readonly "ReportingExportDispatchDto": {
      readonly "reportKey": string;
      readonly "isDryRun": boolean;
      readonly "queuedOutboxEventId": string | null;
      readonly "estimatedRowCount": unknown;
      readonly "dispatchedAtUtc": string;
    };
    readonly "ResolveDuplicatePersonRequest": {
      readonly "mergeIntoPrimary": boolean;
      readonly "primaryEmployeeId": string | null;
      readonly "auditReason": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "ResourcePolicyDto": {
      readonly "id": string;
      readonly "applicationUserId": string;
      readonly "operationCode": string;
      readonly "resourceType": string;
      readonly "resourceIdPattern": string;
      readonly "effect": string;
      readonly "rowVersion": unknown;
      readonly "createdAtUtc": string;
    };
    readonly "RestoreHeadingSectionResultDto": {
      readonly "documentKey": string;
      readonly "sectionPath": string;
      readonly "restoredAtUtc": string;
    };
    readonly "RestoreSectionRequest": {
      readonly "documentKey": string;
      readonly "sectionPath": string;
      readonly "auditReason": string;
    };
    readonly "RetryPurchaseRequestRequest": {
      readonly "expectedRowVersion": unknown;
    };
    readonly "RevokeCredentialReleaseRequest": {
      readonly "auditReason": string;
    };
    readonly "RoleCreatedDto": {
      readonly "id": string;
      readonly "code": string;
      readonly "name": string;
      readonly "rowVersion": unknown;
    };
    readonly "RolePermissionsUpdatedDto": {
      readonly "roleId": string;
      readonly "permissionCodes": ReadonlyArray<string>;
      readonly "rowVersion": unknown;
    };
    readonly "RoleSummaryDto": {
      readonly "id": string;
      readonly "code": string;
      readonly "name": string;
      readonly "description": string;
      readonly "rowVersion": unknown;
      readonly "permissionCodes": ReadonlyArray<string>;
    };
    readonly "SafeRestoreRequest": {
      readonly "targetVersionId": string;
      readonly "expectedLiveRowVersion": unknown;
      readonly "fieldMask": ReadonlyArray<string>;
      readonly "auditReason": string;
      readonly "expectedLiveSnapshotJson"?: string | null;
    };
    readonly "SafeRestoreResultDto": {
      readonly "entityType": string;
      readonly "entityId": string;
      readonly "restoredFromVersionId": string;
      readonly "restoredFields": ReadonlyArray<string>;
      readonly "restoredAtUtc": string;
    };
    readonly "SafetyGateRequest": {
      readonly "contractKey": string;
      readonly "sheetTabName": string;
      readonly "observedHeaders": ReadonlyArray<string>;
    };
    readonly "SavePurchaseRequestDetailsRequest": {
      readonly "categoryName": string | null;
      readonly "supplierName": string | null;
      readonly "supplierAddress": string | null;
      readonly "vatStatus": components['schemas']["VatStatus"];
      readonly "expectedRowVersion": unknown;
      readonly "reminderDays"?: unknown | null;
      readonly "requestDays"?: unknown | null;
      readonly "createAutomatically"?: boolean;
    };
    readonly "SendGoogleChatMessageRequest": {
      readonly "text": string;
      readonly "threadName"?: string | null;
    };
    readonly "ServiceAccountCreatedDto": {
      readonly "id": string;
      readonly "serviceId": string;
      readonly "accountIdentifier": string;
      readonly "displayLabel": string;
      readonly "isSharedAccount": boolean;
      readonly "externalStatus": string;
      readonly "verificationStatus": string;
      readonly "rowVersion": unknown;
      readonly "hasStoredPassword": boolean;
    };
    readonly "ServiceAccountDetailDto": {
      readonly "id": string;
      readonly "serviceId": string;
      readonly "accountIdentifier": string;
      readonly "displayLabel": string;
      readonly "isSharedAccount": boolean;
      readonly "hasStoredPassword": boolean;
      readonly "externalStatus": string;
      readonly "verificationStatus": string;
      readonly "rowVersion": unknown;
    };
    readonly "ServiceAccountDto": {
      readonly "id": string;
      readonly "serviceId": string;
      readonly "serviceBusinessId": string;
      readonly "serviceName": string;
      readonly "accountIdentifier": string;
      readonly "displayLabel": string;
      readonly "isSharedAccount": boolean;
      readonly "externalStatus": string;
      readonly "verificationStatus": string;
      readonly "verifiedAtUtc": string | null;
      readonly "activeAssignmentCount": unknown;
      readonly "rowVersion": unknown;
      readonly "passwordUpdatedAtUtc"?: string | null;
      readonly "hasStoredPassword"?: boolean;
    };
    readonly "ServiceAccountUpdatedDto": {
      readonly "id": string;
      readonly "displayLabel": string;
      readonly "hasStoredPassword": boolean;
      readonly "rowVersion": unknown;
    };
    readonly "ServiceCreatedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "name": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "ServiceDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "name": string;
      readonly "category": string;
      readonly "providerVendor": string | null;
      readonly "portalUrl": string | null;
      readonly "status": string;
      readonly "notes": string | null;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "ServiceEmployeeAccessItemDto": {
      readonly "assignmentId": string;
      readonly "serviceId": string;
      readonly "serviceAccountId": string;
      readonly "accountIdentifier": string;
      readonly "isSharedAccount": boolean;
      readonly "employeeId": string;
      readonly "employeeBusinessId": string;
      readonly "employeeFullName": string;
      readonly "accessRole": string;
      readonly "status": string;
      readonly "grantedAtUtc": string;
      readonly "rowVersion": unknown;
      readonly "externalAccountStatus"?: string;
    };
    readonly "ServiceStatus": number;
    readonly "ServiceUpdatedDto": {
      readonly "id": string;
      readonly "name": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "SessionRevocationResultDto": {
      readonly "targetUserId": string;
      readonly "revokedSessionCount": unknown;
      readonly "revokedAtUtc": string;
    };
    readonly "SetRolePermissionsRequest": {
      readonly "permissionIds": ReadonlyArray<string>;
      readonly "expectedRowVersion": unknown;
      readonly "auditReason": string;
    };
    readonly "SignOutSessionDto": {
      readonly "sessionId": string;
      readonly "revoked": boolean;
      readonly "processedAtUtc": string;
    };
    readonly "SubscriptionCreatedDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "serviceId": string;
      readonly "planName": string;
      readonly "cycle": string;
      readonly "expectedAmount": unknown;
      readonly "currencyCode": string;
      readonly "verificationStatus": string;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "SubscriptionDueSummaryDto": {
      readonly "id": string;
      readonly "businessId": string;
      readonly "serviceId": string;
      readonly "serviceName": string;
      readonly "planName": string;
      readonly "cycle": string;
      readonly "expectedAmount": unknown;
      readonly "currencyCode": string;
      readonly "subscriptionStatus": string;
      readonly "verificationStatus": string;
      readonly "verifiedNextDueDate": string | null;
      readonly "calculatedDueStatus": string;
      readonly "rowVersion": unknown;
      readonly "createdByActorId"?: string;
      readonly "createdByDisplayName"?: string;
      readonly "createdAtUtc"?: string | null;
    };
    readonly "SubscriptionDueVerifiedDto": {
      readonly "subscriptionId": string;
      readonly "verifiedNextDueDate": string;
      readonly "verificationStatus": string;
      readonly "calculatedDueStatus": string;
      readonly "rowVersion": unknown;
    };
    readonly "SubscriptionStatus": number;
    readonly "SubscriptionStatusChangedDto": {
      readonly "id": string;
      readonly "status": string;
      readonly "rowVersion": unknown;
    };
    readonly "SubscriptionUpdatedDto": {
      readonly "id": string;
      readonly "planName": string;
      readonly "cycle": string;
      readonly "expectedAmount": unknown;
      readonly "currencyCode": string;
      readonly "verificationStatus": string;
      readonly "rowVersion": unknown;
    };
    readonly "SuspendUserRequest": {
      readonly "expectedRowVersion": unknown;
      readonly "auditReason": string;
    };
    readonly "SyncZohoBiginRequest": {
      readonly "fullBackfill"?: boolean;
    };
    readonly "ToggleScheduleStatusRequest": {
      readonly "pause": boolean;
    };
    readonly "TriageExceptionRequest": {
      readonly "disposition": components['schemas']["QualityDisposition"];
      readonly "resolutionNotes": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "TriggerSyncRequest": {
      readonly "mode": string;
      readonly "spreadsheetId": string | null;
      readonly "inlineEntries": ReadonlyArray<components['schemas']["LoginRegistrySheetEntry"]> | null;
    };
    readonly "UpcomingItinerariesReportDto": {
      readonly "sourceLabel": string;
      readonly "startDate": string;
      readonly "endDate": string;
      readonly "windowLabel": string;
      readonly "upcomingPlansCount": unknown;
      readonly "taskOwnerCount": unknown;
      readonly "plannedDateCount": unknown;
      readonly "reviewItemCount": unknown;
      readonly "sourceSummary": components['schemas']["UpcomingItinerariesSourceSummaryDto"];
      readonly "ownerSections": ReadonlyArray<components['schemas']["UpcomingItineraryOwnerSectionDto"]>;
      readonly "sourceChecks": ReadonlyArray<components['schemas']["UpcomingItinerarySourceCheckDto"]>;
      readonly "generatedAtUtc": string;
      readonly "discoveredActors"?: ReadonlyArray<components['schemas']["CrmDiscoveredActorDto"]> | null;
    };
    readonly "UpcomingItinerariesSourceSummaryDto": {
      readonly "totalSourceRows": unknown;
      readonly "includedRows": unknown;
      readonly "outsideWindowRows": unknown;
      readonly "closedRows": unknown;
      readonly "unknownStatusRows": unknown;
      readonly "invalidDateRows": unknown;
      readonly "blankOwnerRows": unknown;
      readonly "excludedOwnerRows": unknown;
      readonly "duplicateIdRows": unknown;
    };
    readonly "UpcomingItineraryItemDto": {
      readonly "dueDate": string;
      readonly "dueDateLabel": string;
      readonly "itineraryType": string;
      readonly "subject": string;
      readonly "relatedTo": string;
      readonly "contactName": string;
      readonly "priority": string;
      readonly "status": string;
      readonly "notes": string;
    };
    readonly "UpcomingItineraryOwnerSectionDto": {
      readonly "taskOwner": string;
      readonly "planCount": unknown;
      readonly "distinctDateCount": unknown;
      readonly "firstDate": string;
      readonly "lastDate": string;
      readonly "dateSpanLabel": string;
      readonly "items": ReadonlyArray<components['schemas']["UpcomingItineraryItemDto"]>;
    };
    readonly "UpcomingItinerarySourceCheckDto": {
      readonly "level": string;
      readonly "sourceRow": unknown;
      readonly "taskOwner": string;
      readonly "checkName": string;
      readonly "sourceValueOrNote": string;
      readonly "recommendedAction": string;
    };
    readonly "UpdateDepartmentRequest": {
      readonly "name": string;
      readonly "description": string | null;
      readonly "status": components['schemas']["DepartmentStatus"];
      readonly "parentDepartmentId": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateEmployeeDepartmentRequest": {
      readonly "newDepartmentId": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateEmployeeProfileRequest": {
      readonly "firstName": string;
      readonly "middleName": string | null;
      readonly "lastName": string;
      readonly "suffix": string | null;
      readonly "workEmail": string;
      readonly "jobTitle": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateEmployeeStatusRequest": {
      readonly "newStatus": components['schemas']["EmploymentStatus"];
      readonly "endDate": string | null;
      readonly "auditReason": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateExternalAccountStatusRequest": {
      readonly "newStatus": components['schemas']["ExternalAccountStatus"];
      readonly "auditReason": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateServiceAccountRequest": {
      readonly "displayLabel": string;
      readonly "expectedRowVersion": unknown;
      readonly "newPassword"?: string | null;
      readonly "removePassword"?: boolean;
    };
    readonly "UpdateServiceRequest": {
      readonly "name": string;
      readonly "category": string;
      readonly "providerVendor": string | null;
      readonly "portalUrl": string | null;
      readonly "status": components['schemas']["ServiceStatus"];
      readonly "notes": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateSubscriptionRequest": {
      readonly "planName": string;
      readonly "cycle": components['schemas']["BillingCycle"];
      readonly "expectedAmount": unknown;
      readonly "currencyCode": string;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateUserRequest": {
      readonly "displayName": string;
      readonly "linkedEmployeeId": string | null;
      readonly "credentialVaultUri": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpdateVerifiedNextDueRequest": {
      readonly "verifiedNextDueDate": string;
      readonly "verificationStatus": components['schemas']["BillingVerificationStatus"];
      readonly "verificationNotes": string | null;
      readonly "expectedRowVersion": unknown;
    };
    readonly "UpsertEmployeeChatIdentityRequest": {
      readonly "googleChatUserResourceName": string;
      readonly "directMessageSpaceName": string | null;
      readonly "resolutionSource": string;
    };
    readonly "UpsertRuleRequest": {
      readonly "code": string;
      readonly "name": string;
      readonly "triggerType": components['schemas']["NotificationTriggerType"];
      readonly "leadDays": unknown | null;
      readonly "severity": components['schemas']["NotificationSeverity"];
      readonly "targetRoleOrScope": string;
      readonly "isEnabled": boolean;
      readonly "description": string | null;
      readonly "expectedRowVersion": unknown | null;
    };
    readonly "UserRoleChangedDto": {
      readonly "userId": string;
      readonly "roleId": string;
      readonly "changed": boolean;
    };
    readonly "UserSessionSummaryDto": {
      readonly "sessionId": string;
      readonly "applicationUserId": string;
      readonly "clientIpAddress": string | null;
      readonly "userAgent": string | null;
      readonly "issuedAtUtc": string;
      readonly "expiresAtUtc": string;
      readonly "revokedAtUtc": string | null;
      readonly "revocationReason": string | null;
      readonly "isActive": boolean;
    };
    readonly "VatStatus": number;
    readonly "VoidPaymentRequest": {
      readonly "voidBusinessId": string;
      readonly "auditReason": string;
    };
    readonly "WorkbookInventoryReportDto": {
      readonly "workbookId": string;
      readonly "totalTabs": unknown;
      readonly "totalRows": unknown;
      readonly "inspectedAtUtc": string;
      readonly "tabs": ReadonlyArray<components['schemas']["WorkbookTabInventoryResultDto"]>;
    };
    readonly "WorkbookTabInventoryInput": {
      readonly "tabName": string;
      readonly "contractKey": string;
      readonly "headers": ReadonlyArray<string>;
      readonly "nonEmptyRowCount": unknown;
    };
    readonly "WorkbookTabInventoryResultDto": {
      readonly "tabName": string;
      readonly "contractKey": string;
      readonly "headerFingerprint": string;
      readonly "nonEmptyRowCount": unknown;
      readonly "status": string;
    };
    readonly "ZohoBiginAuthorizeUrlDto": {
      readonly "authorizeUrl": string;
      readonly "dataCenter": string;
      readonly "state": string;
      readonly "scopes": ReadonlyArray<string>;
    };
    readonly "ZohoBiginDisconnectedDto": {
      readonly "disconnected": boolean;
    };
    readonly "ZohoBiginPreflightCheckItemDto": {
      readonly "step": unknown;
      readonly "name": string;
      readonly "passed": boolean;
      readonly "warning": boolean;
      readonly "detail": string;
    };
    readonly "ZohoBiginPreflightReportDto": {
      readonly "passed": boolean;
      readonly "isAdminProfile": boolean;
      readonly "orgId": string | null;
      readonly "orgName": string | null;
      readonly "orgTimeZone": string;
      readonly "licenseEdition": string | null;
      readonly "connectedZohoUserId": string | null;
      readonly "connectedZohoEmail": string | null;
      readonly "connectedProfileName": string | null;
      readonly "supportsIfModifiedSince": boolean;
      readonly "callsUsesLegacyWhoWhatKeys": boolean;
      readonly "teamPipelineCount": unknown;
      readonly "checks": ReadonlyArray<components['schemas']["ZohoBiginPreflightCheckItemDto"]>;
      readonly "verifiedAtUtc": string;
      readonly "discoveredSchemaJson"?: string | null;
    };
    readonly "ZohoBiginStatusDto": {
      readonly "isEnabled": boolean;
      readonly "isConnected": boolean;
      readonly "status": string;
      readonly "dataCenter": string;
      readonly "orgName": string | null;
      readonly "orgTimeZone": string;
      readonly "licenseEdition": string | null;
      readonly "connectedZohoEmail": string | null;
      readonly "connectedProfileName": string | null;
      readonly "isAdminProfile": boolean;
      readonly "supportsIfModifiedSince": boolean;
      readonly "grantedScopes": ReadonlyArray<string>;
      readonly "connectedAtUtc": string | null;
      readonly "lastPreflightAtUtc": string | null;
      readonly "lastActivitySyncAtUtc": string | null;
      readonly "lastDeletedSyncAtUtc": string | null;
      readonly "lastCountReconcileAtUtc": string | null;
      readonly "lastErrorCode": string | null;
      readonly "lastErrorMessage": string | null;
      readonly "cachedTasksCount": unknown;
      readonly "cachedEventsCount": unknown;
      readonly "cachedCallsCount": unknown;
      readonly "cachedNotesCount": unknown;
      readonly "auditEventsCount": unknown;
      readonly "pipelinesCacheCount": unknown;
      readonly "contactsCacheCount": unknown;
      readonly "preflightSummaryJson": string | null;
      readonly "lastSyncSummaryJson": string | null;
      readonly "oAuthRedirectConfigured": boolean;
      readonly "requiredReadScopes": ReadonlyArray<string>;
    };
    readonly "ZohoBiginSyncRunResultDto": {
      readonly "succeeded": boolean;
      readonly "durationMs": unknown;
      readonly "apiCallsUsed": unknown;
      readonly "pipelinesSynced": unknown;
      readonly "contactsSynced": unknown;
      readonly "accountsSynced": unknown;
      readonly "usersSynced": unknown;
      readonly "activeActivitiesUpserted": unknown;
      readonly "deletedRecordsProcessed": unknown;
      readonly "auditEventsAppended": unknown;
      readonly "countDriftSummary": string | null;
      readonly "errorMessage": string | null;
      readonly "completedAtUtc": string;
    };
  };
}

export interface paths {
  readonly "/api/v1/access/assignments/by-employee/{employeeId}": {
    readonly get: {
      readonly operationId: "GetServicesByEmployee";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["EmployeeServiceAccessItemDto"]>;
    };
  };
  readonly "/api/v1/access/assignments/by-service/{serviceId}": {
    readonly get: {
      readonly operationId: "GetEmployeesByService";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["ServiceEmployeeAccessItemDto"]>;
    };
  };
  readonly "/api/v1/access/assignments/grant": {
    readonly post: {
      readonly operationId: "GrantEmployeeAccess";
      readonly requestBody: components['schemas']["GrantEmployeeAccessRequest"];
      readonly response: components['schemas']["EmployeeAccessGrantedDto"];
    };
  };
  readonly "/api/v1/access/assignments/{assignmentId}/credential-releases": {
    readonly get: {
      readonly operationId: "ListAssignmentCredentialReleases";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["CredentialReleaseStatusDto"]>;
    };
    readonly post: {
      readonly operationId: "IssueCredentialRelease";
      readonly requestBody: null | components['schemas']["IssueCredentialReleaseRequest"];
      readonly response: components['schemas']["CredentialReleaseIssuedDto"];
    };
  };
  readonly "/api/v1/access/assignments/{assignmentId}/remove": {
    readonly post: {
      readonly operationId: "RemoveEmployeeAccess";
      readonly requestBody: components['schemas']["RemoveEmployeeAccessRequest"];
      readonly response: components['schemas']["EmployeeAccessRemovedDto"];
    };
  };
  readonly "/api/v1/access/credential-releases/{releaseId}": {
    readonly get: {
      readonly operationId: "GetCredentialReleaseStatus";
      readonly requestBody: never;
      readonly response: components['schemas']["CredentialReleaseStatusDto"];
    };
  };
  readonly "/api/v1/access/credential-releases/{releaseId}/redeem": {
    readonly post: {
      readonly operationId: "RedeemCredentialRelease";
      readonly requestBody: never;
      readonly response: components['schemas']["CredentialReleaseRedeemedResponse"];
    };
  };
  readonly "/api/v1/access/credential-releases/{releaseId}/revoke": {
    readonly post: {
      readonly operationId: "RevokeCredentialRelease";
      readonly requestBody: components['schemas']["RevokeCredentialReleaseRequest"];
      readonly response: components['schemas']["CredentialReleaseRevokedDto"];
    };
  };
  readonly "/api/v1/access/service-accounts": {
    readonly get: {
      readonly operationId: "ListServiceAccounts";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["ServiceAccountDto"]>;
    };
    readonly post: {
      readonly operationId: "CreateServiceAccount";
      readonly requestBody: components['schemas']["CreateServiceAccountRequest"];
      readonly response: components['schemas']["ServiceAccountCreatedDto"];
    };
  };
  readonly "/api/v1/access/service-accounts/{serviceAccountId}": {
    readonly get: {
      readonly operationId: "GetServiceAccountById";
      readonly requestBody: never;
      readonly response: components['schemas']["ServiceAccountDetailDto"];
    };
    readonly put: {
      readonly operationId: "UpdateServiceAccount";
      readonly requestBody: components['schemas']["UpdateServiceAccountRequest"];
      readonly response: components['schemas']["ServiceAccountUpdatedDto"];
    };
  };
  readonly "/api/v1/access/service-accounts/{serviceAccountId}/status": {
    readonly post: {
      readonly operationId: "UpdateExternalAccountStatus";
      readonly requestBody: components['schemas']["UpdateExternalAccountStatusRequest"];
      readonly response: components['schemas']["ExternalAccountStatusUpdatedDto"];
    };
  };
  readonly "/api/v1/access/service-accounts/{serviceAccountId}/verify": {
    readonly post: {
      readonly operationId: "RecordProviderVerification";
      readonly requestBody: components['schemas']["RecordProviderVerificationRequest"];
      readonly response: components['schemas']["ProviderVerificationRecordedDto"];
    };
  };
  readonly "/api/v1/access/services": {
    readonly get: {
      readonly operationId: "ListServices";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfServiceDto"];
    };
    readonly post: {
      readonly operationId: "CreateService";
      readonly requestBody: components['schemas']["CreateServiceRequest"];
      readonly response: components['schemas']["ServiceCreatedDto"];
    };
  };
  readonly "/api/v1/access/services/{serviceId}": {
    readonly get: {
      readonly operationId: "GetServiceById";
      readonly requestBody: never;
      readonly response: components['schemas']["ServiceDto"];
    };
    readonly put: {
      readonly operationId: "UpdateService";
      readonly requestBody: components['schemas']["UpdateServiceRequest"];
      readonly response: components['schemas']["ServiceUpdatedDto"];
    };
  };
  readonly "/api/v1/auth/google/bind-first-login": {
    readonly post: {
      readonly operationId: "BindFirstLoginGoogleIdentity";
      readonly requestBody: components['schemas']["GoogleTokenRequest"];
      readonly response: components['schemas']["GoogleLoginSessionDto"];
    };
  };
  readonly "/api/v1/auth/google/complete-login": {
    readonly post: {
      readonly operationId: "CompleteGoogleLogin";
      readonly requestBody: components['schemas']["GoogleTokenRequest"];
      readonly response: components['schemas']["GoogleLoginSessionDto"];
    };
  };
  readonly "/api/v1/billing/payments": {
    readonly get: {
      readonly operationId: "ListPaymentHistory";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfPaymentLedgerItemDto"];
    };
    readonly post: {
      readonly operationId: "RecordPaymentTransaction";
      readonly requestBody: components['schemas']["RecordPaymentRequest"];
      readonly response: components['schemas']["PaymentRecordedDto"];
    };
  };
  readonly "/api/v1/billing/payments-due": {
    readonly get: {
      readonly operationId: "ListPaymentsDue";
      readonly requestBody: never;
      readonly response: components['schemas']["PaymentsDueDto"];
    };
  };
  readonly "/api/v1/billing/payments/{paymentId}/void": {
    readonly post: {
      readonly operationId: "VoidPaymentTransaction";
      readonly requestBody: components['schemas']["VoidPaymentRequest"];
      readonly response: components['schemas']["PaymentVoidedDto"];
    };
  };
  readonly "/api/v1/billing/purchase-requests/{purchaseRequestId}/retry": {
    readonly post: {
      readonly operationId: "RetryPurchaseRequest";
      readonly requestBody: components['schemas']["RetryPurchaseRequestRequest"];
      readonly response: components['schemas']["PurchaseRequestRetriedDto"];
    };
  };
  readonly "/api/v1/billing/subscriptions": {
    readonly post: {
      readonly operationId: "CreateSubscription";
      readonly requestBody: components['schemas']["CreateSubscriptionRequest"];
      readonly response: components['schemas']["SubscriptionCreatedDto"];
    };
  };
  readonly "/api/v1/billing/subscriptions/due-summary": {
    readonly get: {
      readonly operationId: "GetSubscriptionDueSummary";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["SubscriptionDueSummaryDto"]>;
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}": {
    readonly get: {
      readonly operationId: "GetSubscriptionById";
      readonly requestBody: never;
      readonly response: components['schemas']["SubscriptionDueSummaryDto"];
    };
    readonly put: {
      readonly operationId: "UpdateSubscription";
      readonly requestBody: components['schemas']["UpdateSubscriptionRequest"];
      readonly response: components['schemas']["SubscriptionUpdatedDto"];
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}/purchase-request": {
    readonly get: {
      readonly operationId: "GetPurchaseRequestDetails";
      readonly requestBody: never;
      readonly response: components['schemas']["PurchaseRequestDetailsDto"];
    };
    readonly put: {
      readonly operationId: "SavePurchaseRequestDetails";
      readonly requestBody: components['schemas']["SavePurchaseRequestDetailsRequest"];
      readonly response: components['schemas']["PurchaseRequestDetailsDto"];
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}/purchase-request/renewal-summary": {
    readonly get: {
      readonly operationId: "PreviewRenewalSummary";
      readonly requestBody: never;
      readonly response: unknown;
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}/purchase-requests": {
    readonly get: {
      readonly operationId: "ListPurchaseRequests";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["PurchaseRequestDto"]>;
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}/status": {
    readonly post: {
      readonly operationId: "ChangeSubscriptionStatus";
      readonly requestBody: components['schemas']["ChangeSubscriptionStatusRequest"];
      readonly response: components['schemas']["SubscriptionStatusChangedDto"];
    };
  };
  readonly "/api/v1/billing/subscriptions/{subscriptionId}/verify-due": {
    readonly post: {
      readonly operationId: "UpdateVerifiedNextDue";
      readonly requestBody: components['schemas']["UpdateVerifiedNextDueRequest"];
      readonly response: components['schemas']["SubscriptionDueVerifiedDto"];
    };
  };
  readonly "/api/v1/core/departments": {
    readonly get: {
      readonly operationId: "ListDepartments";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfDepartmentDto"];
    };
    readonly post: {
      readonly operationId: "CreateDepartment";
      readonly requestBody: components['schemas']["CreateDepartmentRequest"];
      readonly response: components['schemas']["DepartmentCreatedDto"];
    };
  };
  readonly "/api/v1/core/departments/{departmentId}": {
    readonly get: {
      readonly operationId: "GetDepartmentById";
      readonly requestBody: never;
      readonly response: components['schemas']["DepartmentDto"];
    };
    readonly put: {
      readonly operationId: "UpdateDepartment";
      readonly requestBody: components['schemas']["UpdateDepartmentRequest"];
      readonly response: components['schemas']["DepartmentUpdatedDto"];
    };
  };
  readonly "/api/v1/core/departments/{departmentId}/head": {
    readonly delete: {
      readonly operationId: "ClearDepartmentHead";
      readonly requestBody: never;
      readonly response: components['schemas']["DepartmentHeadClearedDto"];
    };
    readonly post: {
      readonly operationId: "AssignDepartmentHead";
      readonly requestBody: components['schemas']["AssignHeadRequest"];
      readonly response: components['schemas']["DepartmentHeadAssignedDto"];
    };
  };
  readonly "/api/v1/core/employees": {
    readonly get: {
      readonly operationId: "ListEmployees";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfEmployeeListItemDto"];
    };
    readonly post: {
      readonly operationId: "CreateEmployee";
      readonly requestBody: components['schemas']["CreateEmployeeRequest"];
      readonly response: components['schemas']["EmployeeCreatedDto"];
    };
  };
  readonly "/api/v1/core/employees/{employeeId}": {
    readonly put: {
      readonly operationId: "UpdateEmployeeProfile";
      readonly requestBody: components['schemas']["UpdateEmployeeProfileRequest"];
      readonly response: components['schemas']["EmployeeProfileUpdatedDto"];
    };
  };
  readonly "/api/v1/core/employees/{employeeId}/360": {
    readonly get: {
      readonly operationId: "GetEmployee360Profile";
      readonly requestBody: never;
      readonly response: components['schemas']["Employee360ProfileDto"];
    };
  };
  readonly "/api/v1/core/employees/{employeeId}/department": {
    readonly put: {
      readonly operationId: "UpdateEmployeeDepartment";
      readonly requestBody: components['schemas']["UpdateEmployeeDepartmentRequest"];
      readonly response: components['schemas']["EmployeeDepartmentUpdatedDto"];
    };
  };
  readonly "/api/v1/core/employees/{employeeId}/resolve-duplicate": {
    readonly post: {
      readonly operationId: "ResolveDuplicatePerson";
      readonly requestBody: components['schemas']["ResolveDuplicatePersonRequest"];
      readonly response: components['schemas']["DuplicatePersonResolvedDto"];
    };
  };
  readonly "/api/v1/core/employees/{employeeId}/status": {
    readonly post: {
      readonly operationId: "UpdateEmployeeStatus";
      readonly requestBody: components['schemas']["UpdateEmployeeStatusRequest"];
      readonly response: components['schemas']["EmployeeStatusUpdatedDto"];
    };
  };
  readonly "/api/v1/governance/audit/events": {
    readonly get: {
      readonly operationId: "SearchAuditEvents";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfAuditEventSummaryDto"];
    };
  };
  readonly "/api/v1/governance/audit/events/{auditEventId}": {
    readonly get: {
      readonly operationId: "GetAuditEventById";
      readonly requestBody: never;
      readonly response: components['schemas']["AuditEventDetailDto"];
    };
  };
  readonly "/api/v1/governance/outbox/dead-letters": {
    readonly get: {
      readonly operationId: "ListDeadLetterOutbox";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["DeadLetterOutboxItemDto"]>;
    };
  };
  readonly "/api/v1/governance/outbox/dead-letters/{outboxMessageId}/replay": {
    readonly post: {
      readonly operationId: "ReplayDeadLetterOutbox";
      readonly requestBody: components['schemas']["ReplayOutboxRequest"];
      readonly response: components['schemas']["OutboxReplayedDto"];
    };
  };
  readonly "/api/v1/governance/safe-restore/restore": {
    readonly post: {
      readonly operationId: "SafeRestoreRecordFields";
      readonly requestBody: components['schemas']["SafeRestoreRequest"];
      readonly response: components['schemas']["SafeRestoreResultDto"];
    };
  };
  readonly "/api/v1/governance/safe-restore/versions": {
    readonly get: {
      readonly operationId: "ListRecordVersions";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["RecordVersionSummaryDto"]>;
    };
  };
  readonly "/api/v1/governance/safe-restore/versions/{versionId}/diff": {
    readonly get: {
      readonly operationId: "CompareRecordVersionDiff";
      readonly requestBody: never;
      readonly response: components['schemas']["RecordVersionDiffDto"];
    };
  };
  readonly "/api/v1/governance/section-visibility/hidden": {
    readonly get: {
      readonly operationId: "ListHiddenSections";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["HiddenSectionDto"]>;
    };
  };
  readonly "/api/v1/governance/section-visibility/hide": {
    readonly post: {
      readonly operationId: "HideHeadingSections";
      readonly requestBody: components['schemas']["HideSectionsRequest"];
      readonly response: components['schemas']["HideHeadingSectionsResultDto"];
    };
  };
  readonly "/api/v1/governance/section-visibility/restore": {
    readonly post: {
      readonly operationId: "RestoreHeadingSection";
      readonly requestBody: components['schemas']["RestoreSectionRequest"];
      readonly response: components['schemas']["RestoreHeadingSectionResultDto"];
    };
  };
  readonly "/api/v1/identity/permissions": {
    readonly get: {
      readonly operationId: "ListPermissions";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["PermissionSummaryDto"]>;
    };
  };
  readonly "/api/v1/identity/resource-policies": {
    readonly get: {
      readonly operationId: "ListResourcePolicies";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfResourcePolicyDto"];
    };
    readonly post: {
      readonly operationId: "CreateResourcePolicy";
      readonly requestBody: components['schemas']["CreateResourcePolicyRequest"];
      readonly response: components['schemas']["ResourcePolicyDto"];
    };
  };
  readonly "/api/v1/identity/resource-policies/{policyId}": {
    readonly delete: {
      readonly operationId: "DeleteResourcePolicy";
      readonly requestBody: never;
      readonly response: unknown;
    };
  };
  readonly "/api/v1/identity/roles": {
    readonly get: {
      readonly operationId: "ListRoles";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["RoleSummaryDto"]>;
    };
    readonly post: {
      readonly operationId: "CreateRole";
      readonly requestBody: components['schemas']["CreateRoleRequest"];
      readonly response: components['schemas']["RoleCreatedDto"];
    };
  };
  readonly "/api/v1/identity/roles/{roleId}/permissions": {
    readonly put: {
      readonly operationId: "SetRolePermissions";
      readonly requestBody: components['schemas']["SetRolePermissionsRequest"];
      readonly response: components['schemas']["RolePermissionsUpdatedDto"];
    };
  };
  readonly "/api/v1/identity/sessions/current": {
    readonly get: {
      readonly operationId: "GetCurrentSession";
      readonly requestBody: never;
      readonly response: components['schemas']["CurrentSessionDetails"];
    };
  };
  readonly "/api/v1/identity/sessions/current/sign-out": {
    readonly post: {
      readonly operationId: "SignOutCurrentSession";
      readonly requestBody: never;
      readonly response: components['schemas']["SignOutSessionDto"];
    };
  };
  readonly "/api/v1/identity/users": {
    readonly get: {
      readonly operationId: "ListApplicationUsers";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfApplicationUserSummaryDto"];
    };
    readonly post: {
      readonly operationId: "CreateApplicationUser";
      readonly requestBody: components['schemas']["CreateUserRequest"];
      readonly response: components['schemas']["ApplicationUserCreatedDto"];
    };
  };
  readonly "/api/v1/identity/users/{targetUserId}/emergency-disable": {
    readonly post: {
      readonly operationId: "EmergencyDisableUser";
      readonly requestBody: components['schemas']["ReasonRequest"];
      readonly response: components['schemas']["EmergencyDisableResultDto"];
    };
  };
  readonly "/api/v1/identity/users/{targetUserId}/rebind-google": {
    readonly post: {
      readonly operationId: "RebindGoogleIdentity";
      readonly requestBody: components['schemas']["RebindGoogleRequest"];
      readonly response: components['schemas']["RebindGoogleIdentityResultDto"];
    };
  };
  readonly "/api/v1/identity/users/{targetUserId}/sessions/revoke": {
    readonly post: {
      readonly operationId: "RevokeUserSessions";
      readonly requestBody: components['schemas']["ReasonRequest"];
      readonly response: components['schemas']["SessionRevocationResultDto"];
    };
  };
  readonly "/api/v1/identity/users/{userId}": {
    readonly get: {
      readonly operationId: "GetApplicationUserById";
      readonly requestBody: never;
      readonly response: components['schemas']["ApplicationUserDetailDto"];
    };
    readonly put: {
      readonly operationId: "UpdateApplicationUser";
      readonly requestBody: components['schemas']["UpdateUserRequest"];
      readonly response: components['schemas']["ApplicationUserUpdatedDto"];
    };
  };
  readonly "/api/v1/identity/users/{userId}/reactivate": {
    readonly post: {
      readonly operationId: "ReactivateApplicationUser";
      readonly requestBody: components['schemas']["ReactivateUserRequest"];
      readonly response: components['schemas']["ApplicationUserReactivatedDto"];
    };
  };
  readonly "/api/v1/identity/users/{userId}/roles/{roleId}": {
    readonly delete: {
      readonly operationId: "RevokeUserRole";
      readonly requestBody: never;
      readonly response: components['schemas']["UserRoleChangedDto"];
    };
    readonly post: {
      readonly operationId: "AssignUserRole";
      readonly requestBody: never;
      readonly response: components['schemas']["UserRoleChangedDto"];
    };
  };
  readonly "/api/v1/identity/users/{userId}/sessions": {
    readonly get: {
      readonly operationId: "ListUserSessions";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["UserSessionSummaryDto"]>;
    };
  };
  readonly "/api/v1/identity/users/{userId}/suspend": {
    readonly post: {
      readonly operationId: "SuspendApplicationUser";
      readonly requestBody: components['schemas']["SuspendUserRequest"];
      readonly response: components['schemas']["ApplicationUserSuspendedDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/connect": {
    readonly post: {
      readonly operationId: "ConnectGoogleChatInbox";
      readonly requestBody: components['schemas']["ConnectGoogleChatRequest"];
      readonly response: components['schemas']["GoogleChatConnectionStatusDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/connection": {
    readonly delete: {
      readonly operationId: "DisconnectGoogleChatInbox";
      readonly requestBody: never;
      readonly response: components['schemas']["GoogleChatDisconnectedDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/spaces": {
    readonly get: {
      readonly operationId: "ListGoogleChatSpaces";
      readonly requestBody: never;
      readonly response: components['schemas']["GoogleChatSpacesPageDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/spaces/{spaceId}/messages": {
    readonly get: {
      readonly operationId: "ListGoogleChatMessages";
      readonly requestBody: never;
      readonly response: components['schemas']["GoogleChatMessagesPageDto"];
    };
    readonly post: {
      readonly operationId: "SendGoogleChatMessage";
      readonly requestBody: components['schemas']["SendGoogleChatMessageRequest"];
      readonly response: components['schemas']["GoogleChatMessageDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/spaces/{spaceId}/read-state": {
    readonly post: {
      readonly operationId: "MarkGoogleChatSpaceRead";
      readonly requestBody: null | components['schemas']["MarkGoogleChatSpaceReadRequest"];
      readonly response: components['schemas']["GoogleChatReadStateDto"];
    };
  };
  readonly "/api/v1/integrations/google-chat/status": {
    readonly get: {
      readonly operationId: "GetGoogleChatConnectionStatus";
      readonly requestBody: never;
      readonly response: components['schemas']["GoogleChatConnectionStatusDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/connect": {
    readonly post: {
      readonly operationId: "ConnectZohoBigin";
      readonly requestBody: components['schemas']["ConnectZohoBiginRequest"];
      readonly response: components['schemas']["ZohoBiginStatusDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/connection": {
    readonly delete: {
      readonly operationId: "DisconnectZohoBigin";
      readonly requestBody: never;
      readonly response: components['schemas']["ZohoBiginDisconnectedDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/oauth-authorize-url": {
    readonly get: {
      readonly operationId: "GetZohoBiginAuthorizeUrl";
      readonly requestBody: never;
      readonly response: components['schemas']["ZohoBiginAuthorizeUrlDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/preflight": {
    readonly post: {
      readonly operationId: "RunZohoBiginPreflight";
      readonly requestBody: never;
      readonly response: components['schemas']["ZohoBiginPreflightReportDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/status": {
    readonly get: {
      readonly operationId: "GetZohoBiginStatus";
      readonly requestBody: never;
      readonly response: components['schemas']["ZohoBiginStatusDto"];
    };
  };
  readonly "/api/v1/integrations/zoho-bigin/sync": {
    readonly post: {
      readonly operationId: "SyncZohoBiginNow";
      readonly requestBody: null | components['schemas']["SyncZohoBiginRequest"];
      readonly response: components['schemas']["ZohoBiginSyncRunResultDto"];
    };
  };
  readonly "/api/v1/migration/contracts": {
    readonly get: {
      readonly operationId: "ListContractStatuses";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["ContractRegistryStatusDto"]>;
    };
  };
  readonly "/api/v1/migration/contracts/inventory": {
    readonly post: {
      readonly operationId: "RunWorkbookInventory";
      readonly requestBody: components['schemas']["InventoryRequest"];
      readonly response: components['schemas']["WorkbookInventoryReportDto"];
    };
  };
  readonly "/api/v1/migration/contracts/safety-gate": {
    readonly post: {
      readonly operationId: "ExecuteContractSafetyGate";
      readonly requestBody: components['schemas']["SafetyGateRequest"];
      readonly response: components['schemas']["ContractSafetyGateResultDto"];
    };
  };
  readonly "/api/v1/migration/login-registry-sync/health": {
    readonly get: {
      readonly operationId: "GetLoginRegistrySyncHealth";
      readonly requestBody: never;
      readonly response: components['schemas']["LoginRegistrySyncHealthDto"];
    };
  };
  readonly "/api/v1/migration/login-registry-sync/run": {
    readonly post: {
      readonly operationId: "SyncLoginRegistrySheet";
      readonly requestBody: components['schemas']["TriggerSyncRequest"];
      readonly response: components['schemas']["LoginRegistrySyncResultDto"];
    };
  };
  readonly "/api/v1/migration/quality-exceptions": {
    readonly get: {
      readonly operationId: "ListQualityExceptions";
      readonly requestBody: never;
      readonly response: components['schemas']["CursorPageOfDataQualityExceptionDto"];
    };
  };
  readonly "/api/v1/migration/quality-exceptions/profile": {
    readonly post: {
      readonly operationId: "RunDataQualityProfiler";
      readonly requestBody: components['schemas']["QualityProfilerRequest"];
      readonly response: components['schemas']["DataQualityProfileResultDto"];
    };
  };
  readonly "/api/v1/migration/quality-exceptions/{exceptionId}/triage": {
    readonly post: {
      readonly operationId: "TriageQualityException";
      readonly requestBody: components['schemas']["TriageExceptionRequest"];
      readonly response: components['schemas']["DataQualityExceptionDto"];
    };
  };
  readonly "/api/v1/migration/rehearsals": {
    readonly get: {
      readonly operationId: "GetMigrationReconciliationReport";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["MigrationReconciliationScorecardDto"]>;
    };
    readonly post: {
      readonly operationId: "ExecuteMigrationRehearsal";
      readonly requestBody: components['schemas']["ExecuteRehearsalRequest"];
      readonly response: components['schemas']["MigrationReconciliationScorecardDto"];
    };
  };
  readonly "/api/v1/migration/rehearsals/cutover": {
    readonly post: {
      readonly operationId: "ExecuteControlledMigrationCutover";
      readonly requestBody: components['schemas']["ExecuteControlledCutoverRequest"];
      readonly response: components['schemas']["MigrationReconciliationScorecardDto"];
    };
  };
  readonly "/api/v1/notifications": {
    readonly get: {
      readonly operationId: "ListUserNotifications";
      readonly requestBody: never;
      readonly response: components['schemas']["NotificationInboxPageDto"];
    };
  };
  readonly "/api/v1/notifications/chat-identities/onboard-event": {
    readonly post: {
      readonly operationId: "RecordGoogleChatOnboardingEvent";
      readonly requestBody: components['schemas']["RecordGoogleChatOnboardingEventRequest"];
      readonly response: components['schemas']["EmployeeChatIdentityDto"];
    };
  };
  readonly "/api/v1/notifications/chat-identities/{employeeId}": {
    readonly get: {
      readonly operationId: "GetEmployeeChatIdentity";
      readonly requestBody: never;
      readonly response: components['schemas']["EmployeeChatIdentityDto"];
    };
    readonly put: {
      readonly operationId: "UpsertEmployeeChatIdentity";
      readonly requestBody: components['schemas']["UpsertEmployeeChatIdentityRequest"];
      readonly response: components['schemas']["EmployeeChatIdentityDto"];
    };
  };
  readonly "/api/v1/notifications/dispatch": {
    readonly post: {
      readonly operationId: "DispatchEventNotification";
      readonly requestBody: components['schemas']["DispatchNotificationRequest"];
      readonly response: components['schemas']["NotificationDispatchedDto"];
    };
  };
  readonly "/api/v1/notifications/evaluate-due": {
    readonly post: {
      readonly operationId: "EvaluateFutureDueNotifications";
      readonly requestBody: never;
      readonly response: components['schemas']["FutureDueSweepResultDto"];
    };
  };
  readonly "/api/v1/notifications/read-all": {
    readonly post: {
      readonly operationId: "MarkAllNotificationsRead";
      readonly requestBody: never;
      readonly response: components['schemas']["MarkAllNotificationsReadDto"];
    };
  };
  readonly "/api/v1/notifications/rules": {
    readonly get: {
      readonly operationId: "ListNotificationRules";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["NotificationRuleDto"]>;
    };
    readonly put: {
      readonly operationId: "UpsertNotificationRule";
      readonly requestBody: components['schemas']["UpsertRuleRequest"];
      readonly response: components['schemas']["NotificationRuleDto"];
    };
  };
  readonly "/api/v1/notifications/{notificationId}/dismiss": {
    readonly post: {
      readonly operationId: "DismissNotification";
      readonly requestBody: components['schemas']["DismissNotificationRequest"];
      readonly response: components['schemas']["NotificationDismissedDto"];
    };
  };
  readonly "/api/v1/notifications/{notificationId}/read": {
    readonly post: {
      readonly operationId: "MarkNotificationRead";
      readonly requestBody: components['schemas']["MarkReadRequest"];
      readonly response: components['schemas']["NotificationReadDto"];
    };
  };
  readonly "/api/v1/reporting/crm/activity-logs/analyze": {
    readonly post: {
      readonly operationId: "AnalyzeCrmActivityLogs";
      readonly requestBody: components['schemas']["AnalyzeCrmActivityLogsRequest"];
      readonly response: components['schemas']["CrmActivityReportDto"];
    };
  };
  readonly "/api/v1/reporting/crm/activity-logs/export": {
    readonly post: {
      readonly operationId: "ExportCrmActivityLogs";
      readonly requestBody: components['schemas']["ExportCrmActivityLogsRequest"];
      readonly response: unknown;
    };
  };
  readonly "/api/v1/reporting/crm/deliveries": {
    readonly get: {
      readonly operationId: "ListCrmReportDeliveries";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["CrmReportDeliveryDto"]>;
    };
  };
  readonly "/api/v1/reporting/crm/forward": {
    readonly post: {
      readonly operationId: "ForwardCrmReportToChat";
      readonly requestBody: components['schemas']["ForwardCrmReportToChatRequest"];
      readonly response: components['schemas']["CrmReportDeliveryDto"];
    };
  };
  readonly "/api/v1/reporting/crm/schedules": {
    readonly get: {
      readonly operationId: "ListCrmAutoSendSchedules";
      readonly requestBody: never;
      readonly response: ReadonlyArray<components['schemas']["CrmAutoSendScheduleDto"]>;
    };
    readonly post: {
      readonly operationId: "CreateCrmAutoSendSchedule";
      readonly requestBody: components['schemas']["CreateCrmAutoSendScheduleRequest"];
      readonly response: components['schemas']["CrmAutoSendScheduleDto"];
    };
  };
  readonly "/api/v1/reporting/crm/schedules/{scheduleId}/run-now": {
    readonly post: {
      readonly operationId: "TriggerCrmAutoSendScheduleNow";
      readonly requestBody: never;
      readonly response: components['schemas']["CrmAutoSendScheduleDto"];
    };
  };
  readonly "/api/v1/reporting/crm/schedules/{scheduleId}/status": {
    readonly post: {
      readonly operationId: "ToggleCrmAutoSendScheduleStatus";
      readonly requestBody: components['schemas']["ToggleScheduleStatusRequest"];
      readonly response: components['schemas']["CrmAutoSendScheduleDto"];
    };
  };
  readonly "/api/v1/reporting/crm/shared/{deliveryId}": {
    readonly get: {
      readonly operationId: "GetSharedCrmReportById";
      readonly requestBody: never;
      readonly response: components['schemas']["CrmSharedReportDetailDto"];
    };
  };
  readonly "/api/v1/reporting/crm/shared/{deliveryId}/download": {
    readonly get: {
      readonly operationId: "DownloadSharedCrmReportFile";
      readonly requestBody: never;
      readonly response: unknown;
    };
  };
  readonly "/api/v1/reporting/crm/spaces/{spaceId}/viewer-alignment": {
    readonly post: {
      readonly operationId: "InspectChatSpaceViewerAlignment";
      readonly requestBody: components['schemas']["InspectSpaceViewerAlignmentRequest"];
      readonly response: components['schemas']["CrmSpaceViewerAlignmentDto"];
    };
  };
  readonly "/api/v1/reporting/crm/upcoming-itineraries/analyze": {
    readonly post: {
      readonly operationId: "AnalyzeUpcomingItineraries";
      readonly requestBody: components['schemas']["AnalyzeUpcomingItinerariesRequest"];
      readonly response: components['schemas']["UpcomingItinerariesReportDto"];
    };
  };
  readonly "/api/v1/reporting/crm/upcoming-itineraries/export": {
    readonly post: {
      readonly operationId: "ExportUpcomingItineraries";
      readonly requestBody: components['schemas']["ExportUpcomingItinerariesRequest"];
      readonly response: unknown;
    };
  };
  readonly "/api/v1/reporting/exports/files/{reportKey}": {
    readonly get: {
      readonly operationId: "DownloadReportFile";
      readonly requestBody: never;
      readonly response: unknown;
    };
  };
  readonly "/api/v1/reporting/exports/files/{reportKey}/preview": {
    readonly get: {
      readonly operationId: "PreviewReportExport";
      readonly requestBody: never;
      readonly response: components['schemas']["ReportPreviewDto"];
    };
  };
  readonly "/api/v1/reporting/exports/sheet": {
    readonly post: {
      readonly operationId: "ExportReportingSummarySheet";
      readonly requestBody: components['schemas']["ExportSummarySheetRequest"];
      readonly response: components['schemas']["ReportingExportDispatchDto"];
    };
  };
  readonly "/api/v1/reporting/overview": {
    readonly get: {
      readonly operationId: "GetWorkspaceOverview";
      readonly requestBody: never;
      readonly response: components['schemas']["OverviewDashboardDto"];
    };
  };
  readonly "/api/v1/reporting/search": {
    readonly get: {
      readonly operationId: "ExecuteAuthorizedRankedSearch";
      readonly requestBody: never;
      readonly response: components['schemas']["RankedSearchResultDto"];
    };
  };
  readonly "/health/live": {
    readonly get: {
      readonly operationId: "GetHealthLiveness";
      readonly requestBody: never;
      readonly response: components['schemas']["HealthStatusResponse"];
    };
  };
  readonly "/health/ready": {
    readonly get: {
      readonly operationId: "GetHealthReadiness";
      readonly requestBody: never;
      readonly response: components['schemas']["HealthStatusResponse"];
    };
  };
}

export type ApiSchema<K extends keyof components['schemas']> = components['schemas'][K];
export type ApiRoutePath = keyof paths;
