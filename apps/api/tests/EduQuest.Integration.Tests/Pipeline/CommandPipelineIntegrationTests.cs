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
using Xunit;

namespace EduQuest.Integration.Tests.Pipeline;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class CommandPipelineIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task CommandPipeline_UnauthorizedActor_ShouldFailAtStage4_BeforeValidationOrIdempotency()
    {
        await fixture.ResetOutboxTablesAsync();

        var trace = new List<string>();
        await using var sp = BuildPipelineProvider(
            allowAuthorization: false,
            trace,
            out var handlerCounter,
            out _);

        using var scope = sp.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();

        // Payload intentionally invalid (Amount = -50) AND empty idempotency key to prove Stage 4 fires first.
        var command = new ProbePaymentCommand(IdempotencyKey: "", Amount: -50m, SimulateConcurrencyFault: false);
        var result = await dispatcher.SendAsync(command);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("PROBE_DENIED", result.Error.Code);
        Assert.Equal(0, handlerCounter.Invocations);
        Assert.Equal(["authz:ProbePayment"], trace);
    }

    [Fact]
    public async Task CommandPipeline_DuplicateIdempotencyKey_ShouldReplayStoredResultWithoutReExecutingHandler()
    {
        await fixture.ResetOutboxTablesAsync();

        var trace = new List<string>();
        await using var sp = BuildPipelineProvider(
            allowAuthorization: true,
            trace,
            out var handlerCounter,
            out var auditRecorder);

        var key = $"pay-{Guid.CreateVersion7():N}";
        var command = new ProbePaymentCommand(IdempotencyKey: key, Amount: 1250.00m, SimulateConcurrencyFault: false);

        Result<ProbePaymentResponse> firstResult;
        using (var scope1 = sp.CreateScope())
        {
            var dispatcher = scope1.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            firstResult = await dispatcher.SendAsync(command);
        }

        Result<ProbePaymentResponse> replayResult;
        using (var scope2 = sp.CreateScope())
        {
            var dispatcher = scope2.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            replayResult = await dispatcher.SendAsync(command);
        }

        Assert.True(firstResult.IsSuccess);
        Assert.True(replayResult.IsSuccess);
        Assert.Equal(firstResult.Value.ReceiptId, replayResult.Value.ReceiptId);
        Assert.Equal(1, handlerCounter.Invocations);
        Assert.Equal(1, auditRecorder.SuccessCount);
    }

    [Fact]
    public async Task CommandPipeline_SameIdempotencyKeyWithMutatedPayload_ShouldReturnPayloadMismatchConflict()
    {
        await fixture.ResetOutboxTablesAsync();

        var trace = new List<string>();
        await using var sp = BuildPipelineProvider(
            allowAuthorization: true,
            trace,
            out var handlerCounter,
            out _);

        var key = $"pay-mismatch-{Guid.CreateVersion7():N}";

        using (var scope1 = sp.CreateScope())
        {
            var dispatcher = scope1.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            var first = await dispatcher.SendAsync(new ProbePaymentCommand(key, 100m, false));
            Assert.True(first.IsSuccess);
        }

        using (var scope2 = sp.CreateScope())
        {
            var dispatcher = scope2.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            var mutated = await dispatcher.SendAsync(new ProbePaymentCommand(key, 999m, false));

            Assert.True(mutated.IsFailure);
            Assert.Equal(ErrorType.Conflict, mutated.Error.Type);
            Assert.Equal("IDEMPOTENCY_PAYLOAD_MISMATCH", mutated.Error.Code);
        }

        Assert.Equal(1, handlerCounter.Invocations);
    }

    [Fact]
    public async Task CommandPipeline_OptimisticConcurrencyConflict_ShouldRollbackAndLeaveZeroOutboxRows()
    {
        await fixture.ResetOutboxTablesAsync();

        var trace = new List<string>();
        await using var sp = BuildPipelineProvider(
            allowAuthorization: true,
            trace,
            out _,
            out var auditRecorder);

        var key = $"pay-conflict-{Guid.CreateVersion7():N}";

        using (var scope = sp.CreateScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            var result = await dispatcher.SendAsync(new ProbePaymentCommand(key, 500m, SimulateConcurrencyFault: true));

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal("OPTIMISTIC_CONCURRENCY_CONFLICT", result.Error.Code);
        }

        // Verify PostgreSQL transaction rolled back cleanly: zero orphaned outbox rows and released idempotency lease.
        await using var outboxCountCmd = fixture.DataSource.CreateCommand("SELECT COUNT(*) FROM outbox.outbox_messages;");
        var outboxCount = (long)(await outboxCountCmd.ExecuteScalarAsync())!;
        Assert.Equal(0L, outboxCount);

        await using var idemCountCmd = fixture.DataSource.CreateCommand(
            "SELECT COUNT(*) FROM outbox.idempotency_records WHERE idempotency_key = @key;");
        idemCountCmd.Parameters.AddWithValue("key", key);
        var idemCount = (long)(await idemCountCmd.ExecuteScalarAsync())!;
        Assert.Equal(0L, idemCount);

        Assert.Equal(0, auditRecorder.SuccessCount);
        Assert.Equal(1, auditRecorder.FailureCount);
    }

    [Fact]
    public async Task QueryPipeline_ShouldTraverseOnlyAuthzAndValidation_WithoutOpeningTransactions()
    {
        await fixture.ResetOutboxTablesAsync();

        var trace = new List<string>();
        await using var sp = BuildPipelineProvider(
            allowAuthorization: true,
            trace,
            out _,
            out var auditRecorder);

        using var scope = sp.CreateScope();
        var queryDispatcher = scope.ServiceProvider.GetRequiredService<IQueryDispatcher>();
        var result = await queryDispatcher.QueryAsync(new ProbeReadQuery("EMP-001"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Found:EMP-001", result.Value);
        Assert.Equal(["authz:ProbeRead", "query-handler:EMP-001"], trace);
        Assert.Equal(0, auditRecorder.SuccessCount);
    }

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

        // Register test-only vertical slice handlers & validators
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
        public ProbePaymentCommandValidator()
        {
            RuleFor(x => x.Amount).GreaterThan(0m);
        }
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

            // Stage an outbox row inside the active transaction to verify rollback atomicity on fault.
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
