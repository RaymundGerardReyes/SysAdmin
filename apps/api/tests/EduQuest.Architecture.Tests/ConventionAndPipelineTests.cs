using EduQuest.Application;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Behaviors;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetArchTest.Rules;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class ConventionAndPipelineTests
{
    [Fact]
    public void CommandPipeline_ShouldRegisterExactSixBehaviorsInNonNegotiableOrder()
    {
        var services = new ServiceCollection();
        services.AddEduQuestApplication();

        var registeredBehaviors = services
            .Where(d => d.ServiceType == typeof(ICommandBehavior<,>))
            .Select(d => d.ImplementationType)
            .ToArray();

        var expectedOrder = new Type?[]
        {
            typeof(ServerAuthorizationCommandBehavior<,>),     // Stage 4
            typeof(UnderstandableValidationCommandBehavior<,>), // Stage 5
            typeof(IdempotencyBehavior<,>),                    // Stage 6
            typeof(ContractAndQualityGateBehavior<,>),         // Stage 7
            typeof(TransactionalAuditBehavior<,>),             // Stage 8
            typeof(OptimisticConcurrencyBehavior<,>)           // Stage 9
        };

        Assert.Equal(expectedOrder, registeredBehaviors);
    }

    [Fact]
    public void QueryPipeline_ShouldOnlyRegisterAuthorizationAndValidationBehaviors()
    {
        var services = new ServiceCollection();
        services.AddEduQuestApplication();

        var registeredBehaviors = services
            .Where(d => d.ServiceType == typeof(IQueryBehavior<,>))
            .Select(d => d.ImplementationType)
            .ToArray();

        var expectedOrder = new Type?[]
        {
            typeof(ServerAuthorizationQueryBehavior<,>),       // Stage 4
            typeof(UnderstandableValidationQueryBehavior<,>)   // Stage 5
        };

        Assert.Equal(expectedOrder, registeredBehaviors);
    }

    [Fact]
    public void BusinessRules_ShouldBeSealed_AndResideInDomainAssembly()
    {
        var result = Types.InAssembly(typeof(IBusinessRule).Assembly)
            .That()
            .ImplementInterface(typeof(IBusinessRule))
            .And()
            .AreClasses()
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"All IBusinessRule implementations must be sealed: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void EntityConfigurations_ShouldResideInPersistenceConfigurationsNamespace()
    {
        var result = Types.InAssembly(typeof(EduQuestDbContext).Assembly)
            .That()
            .ImplementInterface(typeof(IEntityTypeConfiguration<>))
            .Should()
            .ResideInNamespace("EduQuest.Infrastructure.Persistence.Configurations")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"EF Core configurations misplaced: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void SafeRestoreAppliers_ShouldExcludeAppendOnlyPaymentLedger()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EduQuestDb"] = "Host=localhost;Port=5432;Database=arch_test;Username=postgres;Password=arch"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddEduQuestInfrastructure(config);

        var applierEntityTypes = services
            .Where(d => d.ServiceType == typeof(ISafeRestoreTargetApplier) && d.ImplementationType is not null)
            .Select(d => d.ImplementationType!)
            .ToArray();

        Assert.DoesNotContain(applierEntityTypes, t => t.Name.Contains(nameof(Payment), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(applierEntityTypes, t => t.Name.Contains(nameof(NotificationDelivery), StringComparison.OrdinalIgnoreCase));
        Assert.Equal(7, applierEntityTypes.Length);
    }

    [Fact]
    public void OutboxEventHandlers_ShouldRegisterAllTwelveCrossContextConsumers_AndActiveWorker()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EduQuestDb"] = "Host=localhost;Port=5432;Database=arch_test;Username=postgres;Password=arch"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddEduQuestInfrastructure(config);

        var handlerTypes = services
            .Where(d => d.ServiceType == typeof(EduQuest.Infrastructure.Persistence.Outbox.IOutboxEventHandler)
                && d.ImplementationType is not null)
            .Select(d => d.ImplementationType!)
            .ToArray();

        Assert.Equal(12, handlerTypes.Length);
        Assert.Contains(services, d => d.ServiceType == typeof(EduQuest.Infrastructure.Persistence.Outbox.OutboxProcessor));
        Assert.Contains(services, d => d.ImplementationType == typeof(EduQuest.Infrastructure.Persistence.Outbox.OutboxDispatchWorker));
    }
}
