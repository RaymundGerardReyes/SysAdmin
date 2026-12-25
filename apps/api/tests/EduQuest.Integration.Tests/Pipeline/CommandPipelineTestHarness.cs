using EduQuest.Application;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using EduQuest.Infrastructure.Persistence.Interceptors;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.Security;
using EduQuest.Integration.Tests.Fixtures;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EduQuest.Integration.Tests.Pipeline;

public sealed partial class CommandPipelineIntegrationTests
{
    private ServiceProvider BuildPipelineProvider(
        bool allowAuthorization,
        List<string> trace,
        out HandlerInvocationCounter counter,
        out RecordingAuditTrailWriter auditRecorder)
    {
        var invocationCounter = new HandlerInvocationCounter();
        var recorder = new RecordingAuditTrailWriter();
        counter = invocationCounter;
        auditRecorder = recorder;

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(fixture.DataSource);
        services.AddSingleton(invocationCounter);
        services.AddSingleton<IAuditTrailWriter>(recorder);
        services.AddSingleton(trace);

        services.AddScoped<CurrentActorContext>(_ =>
        {
            var ctx = new CurrentActorContext();
            ctx.SetCorrelationId($"test-{Guid.CreateVersion7():N}");
            ctx.SetAuthenticatedActor(new AuthenticatedActorSnapshot(
                ActorId: "usr-test-01",
                ActorType: "ApplicationUser",
                SessionId: Guid.CreateVersion7(),
                ClientIpAddress: "127.0.0.1",
                Roles: ["Admin"],
                Permissions: ["*"]));
            return ctx;
        });
        services.AddScoped<ICurrentActorContext>(sp => sp.GetRequiredService<CurrentActorContext>());

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<OptimisticConcurrencyInterceptor>();
        services.AddScoped<SecretRedactionAuditInterceptor>();
        services.AddScoped<DomainEventOutboxInterceptor>();

        services.AddDbContext<EduQuestDbContext>((sp, opts) =>
        {
            opts.UseNpgsql(fixture.DataSource, o => o.MigrationsAssembly("EduQuest.Migrations"));
            opts.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<OptimisticConcurrencyInterceptor>(),
                sp.GetRequiredService<SecretRedactionAuditInterceptor>(),
                sp.GetRequiredService<DomainEventOutboxInterceptor>());
        });

        services.AddScoped<ChangeSetAuditCollector>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIdempotencyStore, PostgresIdempotencyStore>();
        services.AddScoped<IServerAuthorizationService>(_ => new StubAuthorizationService(allowAuthorization, trace));
        services.AddScoped<ISchemaContractDetector, PassingContractDetector>();

        services.AddEduQuestApplicationPipeline();

        services.AddScoped<IControlledCommandHandler<ProbePaymentCommand, ProbePaymentResponse>, ProbePaymentCommandHandler>();
        services.AddScoped<IValidator<ProbePaymentCommand>, ProbePaymentCommandValidator>();
        services.AddScoped<IQueryHandler<ProbeReadQuery, string>, ProbeReadQueryHandler>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
    }

    private sealed record ProbePaymentCommand(
        string IdempotencyKey,
        decimal Amount,
        bool SimulateConcurrencyFault)
        : IControlledCommand<ProbePaymentResponse>
    {
        public string CommandName => "ProbePayment";
    }

    private sealed record ProbePaymentResponse(Guid ReceiptId, decimal Amount);

    private sealed class ProbePaymentCommandValidator : AbstractValidator<ProbePaymentCommand>
    {
        public ProbePaymentCommandValidator() => RuleFor(x => x.Amount).GreaterThan(0m);
    }

    private sealed class ProbePaymentCommandHandler(
        EduQuestDbContext dbContext,
        HandlerInvocationCounter counter)
        : IControlledCommandHandler<ProbePaymentCommand, ProbePaymentResponse>
    {
        public async Task<Result<ProbePaymentResponse>> HandleAsync(
            ProbePaymentCommand command,
            CancellationToken ct)
        {
            counter.Invocations++;
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                EventType = "ProbePaymentRecorded",
                PayloadJson = "{\"probe\":true}",
                CorrelationId = "probe-corr",
                OccurredAtUtc = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
            await dbContext.SaveChangesAsync(ct);

            if (command.SimulateConcurrencyFault)
            {
                throw new OptimisticConcurrencyException("Simulated stale RowVersion", "Payment", "PAY-1");
            }

            return Result<ProbePaymentResponse>.Success(
                new ProbePaymentResponse(Guid.CreateVersion7(), command.Amount));
        }
    }

    private sealed record ProbeReadQuery(string BusinessId) : IQuery<string>
    {
        public string QueryName => "ProbeRead";
    }

    private sealed class ProbeReadQueryHandler(List<string> trace) : IQueryHandler<ProbeReadQuery, string>
    {
        public Task<Result<string>> HandleAsync(ProbeReadQuery query, CancellationToken ct)
        {
            trace.Add($"query-handler:{query.BusinessId}");
            return Task.FromResult(Result<string>.Success($"Found:{query.BusinessId}"));
        }
    }

    private sealed class HandlerInvocationCounter
    {
        public int Invocations { get; set; }
    }

    private sealed class StubAuthorizationService(bool allow, List<string> trace) : IServerAuthorizationService
    {
        public Task<AuthorizationDecision> AuthorizeAsync(AuthorizationRequest request, CancellationToken ct)
        {
            trace.Add($"authz:{request.OperationName}");
            return Task.FromResult(allow
                ? AuthorizationDecision.Allow()
                : AuthorizationDecision.Deny("PROBE_DENIED", "Access denied by test policy."));
        }
    }

    private sealed class PassingContractDetector : ISchemaContractDetector
    {
        public Task<SchemaContractGateResult> EvaluateAsync(
            string contractKey,
            string? sourceSpreadsheetId,
            CancellationToken ct) =>
            Task.FromResult(new SchemaContractGateResult(SchemaContractGateStatus.Valid));
    }

    private sealed class RecordingAuditTrailWriter : IAuditTrailWriter
    {
        public int SuccessCount { get; private set; }
        public int FailureCount { get; private set; }

        public Task StageSuccessAuditAsync(CommandAuditContext context, CancellationToken ct)
        {
            SuccessCount++;
            return Task.CompletedTask;
        }

        public Task RecordFailureAuditAsync(
            CommandAuditContext context,
            string resultStatus,
            string errorCode,
            string errorMessage,
            CancellationToken ct)
        {
            FailureCount++;
            return Task.CompletedTask;
        }
    }
}
