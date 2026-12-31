using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.Reporting;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using EduQuest.Infrastructure.Reporting.Renderers;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Application.Features.Access.Credentials.Commands;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.ZohoBigin;
using EduQuest.Infrastructure.ZohoExpense;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.GoogleSheets;
using EduQuest.Infrastructure.GoogleSheets.Contracts;
using EduQuest.Infrastructure.GoogleSheets.Reporting;
using EduQuest.Infrastructure.GoogleSheets.Synchronization;
using EduQuest.Infrastructure.Observability;
using EduQuest.Infrastructure.Persistence;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using EduQuest.Infrastructure.Persistence.Interceptors;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.Persistence.Queries.Reporting;
using EduQuest.Infrastructure.Persistence.Repositories.Access;
using EduQuest.Infrastructure.Persistence.Repositories.Billing;
using EduQuest.Infrastructure.Persistence.Repositories.Core;
using EduQuest.Infrastructure.Persistence.Repositories.Governance;
using EduQuest.Infrastructure.Persistence.Repositories.Identity;
using EduQuest.Infrastructure.Persistence.Repositories.Integrations;
using EduQuest.Infrastructure.Persistence.Repositories.Migration;
using EduQuest.Infrastructure.Persistence.Repositories.Notifications;
using EduQuest.Infrastructure.Persistence.Repositories.Outbox;
using EduQuest.Infrastructure.Persistence.Seeding;
using EduQuest.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EduQuest.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddEduQuestInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("EduQuestDb")
            ?? configuration["EDUQUEST_DB_CONNECTION_STRING"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "PostgreSQL connection string is missing. Supply ConnectionStrings:EduQuestDb or EDUQUEST_DB_CONNECTION_STRING via dotenvx.");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddEduQuestOpenTelemetry(configuration);

        services.Configure<CloudflareAccessOptions>(
            configuration.GetSection(CloudflareAccessOptions.SectionName));
        services.Configure<GoogleOidcOptions>(
            configuration.GetSection(GoogleOidcOptions.SectionName));
        services.Configure<CredentialReleaseOptions>(
            configuration.GetSection(CredentialReleaseOptions.SectionName));
        services.AddSingleton(sp =>
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CredentialReleaseOptions>>().Value);
        services.Configure<SecretVaultOptions>(
            configuration.GetSection(SecretVaultOptions.SectionName));
        services.Configure<AccountPasswordVaultOptions>(
            configuration.GetSection(AccountPasswordVaultOptions.SectionName));
        services.Configure<GoogleSheetsOptions>(
            configuration.GetSection(GoogleSheetsOptions.SectionName));
        services.AddSingleton<IGoogleChatAccessTokenProvider, GoogleChatBotAccessTokenProvider>();
        services.Configure<GoogleChatOptions>(
            configuration.GetSection(GoogleChatOptions.SectionName));
        services.Configure<GoogleChatInboxOptions>(
            configuration.GetSection(GoogleChatInboxOptions.SectionName));
        services.Configure<OperationalRetentionOptions>(
            configuration.GetSection(OperationalRetentionOptions.SectionName));
        services.AddEduQuestCrmIntelligence(configuration);
        services.AddEduQuestZohoBigin(configuration);
        services.AddEduQuestPurchaseRequests(configuration);
        services.AddHttpClient("GoogleChatOAuth", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddHttpClient("GoogleChatUserApi", (sp, client) =>
        {
            var inboxOpt = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GoogleChatInboxOptions>>().Value;
            var baseUrl = string.IsNullOrWhiteSpace(inboxOpt.ChatApiBaseUrl) ? "https://chat.googleapis.com/v1/" : inboxOpt.ChatApiBaseUrl;
            client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddSingleton<IGoogleChatTokenProtector, AesGcmGoogleChatTokenProtector>();
        services.AddScoped<IGoogleChatOAuthService, GoogleChatOAuthService>();
        services.AddScoped<IGoogleChatConnectionRepository, GoogleChatConnectionRepository>();
        services.AddScoped<GoogleChatUserTokenService>();
        services.AddScoped<GoogleChatMemberNameResolver>();
        services.AddScoped<IGoogleChatUserApiClient, GoogleChatUserApiClient>();
        services.AddScoped<IGoogleChatUserCredentialNoticeSender, GoogleChatUserCredentialNoticeSender>();
        services.AddSingleton<IReportFormatRenderer, CsvReportRenderer>();
        services.AddSingleton<IReportFormatRenderer, XlsxReportRenderer>();
        services.AddSingleton<IReportFormatRenderer, PdfReportRenderer>();
        services.AddSingleton<IReportFormatRenderer, DocxReportRenderer>();
        services.AddScoped<IReportExportService, ReportExportService>();
        services.AddHttpClient<IGoogleChatNotificationClient, GoogleChatNotificationClient>((sp, client) =>
        {
            var chatOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GoogleChatOptions>>().Value;
            var baseUrl = string.IsNullOrWhiteSpace(chatOptions.ApiBaseUrl) ? "https://chat.googleapis.com/v1/" : chatOptions.ApiBaseUrl;
            client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : $"{baseUrl}/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddHttpClient("CloudflareAccessJwks", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Shared NpgsqlDataSource powers EduQuestDbContext, PostgresIdempotencyStore, OutboxRepository, and readiness probe.
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        var dataSource = dataSourceBuilder.Build();
        services.AddSingleton(dataSource);

        // Actor context (read + write views backed by a single scoped instance).
        services.AddScoped<CurrentActorContext>();
        services.AddScoped<ICurrentActorContext>(sp => sp.GetRequiredService<CurrentActorContext>());
        services.AddScoped<ICurrentActorContextAccessor>(sp => sp.GetRequiredService<CurrentActorContext>());

        // Register the 4 EF Core interceptors in exact non-overlapping order: 10a -> 10b -> 10c -> 10d.
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<OptimisticConcurrencyInterceptor>();
        services.AddScoped<ChangeSetAuditCaptureInterceptor>();
        services.AddScoped<SecretRedactionAuditInterceptor>();
        services.AddScoped<DomainEventOutboxInterceptor>();

        services.AddDbContext<EduQuestDbContext>((sp, options) =>
        {
            options.UseNpgsql(dataSource, npgsql =>
            {
                npgsql.MigrationsAssembly("EduQuest.Migrations");
                npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            });

            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<OptimisticConcurrencyInterceptor>(),
                sp.GetRequiredService<ChangeSetAuditCaptureInterceptor>(),
                sp.GetRequiredService<SecretRedactionAuditInterceptor>(),
                sp.GetRequiredService<DomainEventOutboxInterceptor>());
        });

        services.AddScoped<ChangeSetAuditCollector>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIdempotencyStore, PostgresIdempotencyStore>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
        services.AddScoped<IAccessControlRepository, AccessControlRepository>();
        services.AddScoped<PermissionCatalogSeeder>();
        services.AddScoped<BootstrapSeeder>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IRecordVersionRepository, RecordVersionRepository>();
        services.AddScoped<ISectionVisibilityRepository, SectionVisibilityRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IServiceAccountRepository, ServiceAccountRepository>();
        services.AddScoped<IAccessAssignmentRepository, AccessAssignmentRepository>();
        services.AddScoped<ICredentialReleaseRepository, CredentialReleaseRepository>();
        services.AddScoped<IEmployeeChatIdentityRepository, EmployeeChatIdentityRepository>();
        services.AddScoped<IAccountPasswordVault, DatabaseAccountPasswordVault>();
        services.AddScoped<ICredentialRedemptionSecretBuffer, CredentialRedemptionSecretBuffer>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IMigrationRepository, MigrationRepository>();
        services.AddScoped<IReportingSearchService, PostgresRankedSearchService>();
        services.AddScoped<IReportingSheetExporter, BatchedReportingSheetExporter>();
        services.AddSingleton<GoogleSheetsServiceFactory>();
        services.AddSingleton<IReadOnlySheetGateway, ReadOnlySheetGateway>();
        services.AddScoped<ILoginRegistrySyncService, LoginRegistrySheetSynchronizer>();
        services.AddScoped<ICanonicalMigrationCutoverService, CanonicalMigrationCutoverService>();

        // SafeRestore pluggable entity appliers (Slices 2-5; Payment & NotificationDelivery explicitly excluded)
        services.AddScoped<ISafeRestoreTargetApplier, ApplicationUserSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, DepartmentSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, EmployeeSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, ServiceSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, ServiceAccountSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, SubscriptionSafeRestoreApplier>();
        services.AddScoped<ISafeRestoreTargetApplier, NotificationRuleSafeRestoreApplier>();

        // Security, Audit & Outbox live implementations (SchemaContract replaced in Slice 6)
        services.AddSingleton<ICloudflareAccessJwtValidator, CloudflareAccessJwtValidator>();
        services.AddSingleton<IGoogleOidcTokenValidator, GoogleOidcHandler>();
        services.AddSingleton<ISecretVaultResolver, SecretVaultResolver>();
        services.AddScoped<ResourcePolicyEvaluator>();
        services.AddScoped<ISessionRevocationChecker, PostgresSessionRevocationChecker>();
        services.AddScoped<IServerAuthorizationService, ServerAuthorizationService>();
        services.AddScoped<IAuditTrailWriter, PostgresAuditTrailWriter>();
        services.AddSingleton<ISchemaContractCatalog, SchemaContractCatalog>();
        services.AddScoped<ISchemaContractDetector, SchemaContractDetector>();

        // Outbox processor, cross-context handlers, and background workers
        services.AddSingleton<OutboxProcessor>();
        services.AddScoped<IOutboxEventHandler, EmployeeStatusChangedOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, EmployeeOffboardingAccessFlagHandler>();
        services.AddScoped<IOutboxEventHandler, OffboardingNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, AccessGrantedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, AccessRemovedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, CredentialReleaseChatOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, ServiceAccountCredentialRotatedOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, SubscriptionDueVerifiedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, PaymentRecordedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, PaymentVoidedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, RecordFieldsRestoredNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, HeadingSectionVisibilityNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, UserSessionsRevokedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, MigrationRehearsalCompletedNotificationOutboxHandler>();
        services.AddScoped<IOutboxEventHandler, ReportingExportRequestedOutboxHandler>();
        services.AddHostedService<ProductionSecurityStartupValidator>();
        services.AddHostedService<OutboxDispatchWorker>();
        services.AddHostedService<FutureDueNotificationSchedulerWorker>();
        services.AddHostedService<LoginRegistryFastSyncWorker>();
        services.AddHostedService<LoginRegistryFullReconcileWorker>();
        services.AddHostedService<OperationalRetentionWorker>();

        return services;
    }
}
