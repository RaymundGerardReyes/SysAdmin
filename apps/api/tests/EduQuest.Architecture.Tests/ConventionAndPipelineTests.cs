using EduQuest.Application;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Behaviors;
using EduQuest.Application.Security;
using EduQuest.Domain.Billing.Payments;
using FluentValidation;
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

    [Fact]
    public void AllControlledCommands_ShouldHaveCorrespondingFluentValidator()
    {
        var applicationAssembly = typeof(EduQuest.Application.DependencyInjection).Assembly;

        var commandTypes = applicationAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.GetInterfaces().Any(i => i.IsGenericType
                    && i.GetGenericTypeDefinition() == typeof(IControlledCommand<>)))
            .ToArray();

        var validatedCommandTypes = applicationAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>))
                .Select(i => i.GetGenericArguments()[0]))
            .ToHashSet();

        var missing = commandTypes
            .Where(cmd => !validatedCommandTypes.Contains(cmd))
            .Select(cmd => cmd.FullName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            missing.Length == 0,
            $"Every IControlledCommand must have a corresponding AbstractValidator<T>. Missing: {string.Join(", ", missing)}");
    }

    [Fact]
    public void AllOperations_ShouldBeRegisteredInPermissionCatalog()
    {
        var applicationAssembly = typeof(EduQuest.Application.DependencyInjection).Assembly;

        var operationTypes = applicationAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                && t.GetInterfaces().Any(i => i.IsGenericType
                    && (i.GetGenericTypeDefinition() == typeof(IControlledCommand<>)
                        || i.GetGenericTypeDefinition() == typeof(IQuery<>))))
            .ToArray();

        var missing = new List<string>();
        foreach (var opType in operationTypes)
        {
            var uninitialized = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(opType);
            var isCommand = opType.GetInterfaces().Any(i => i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IControlledCommand<>));
            var prop = opType.GetProperty(isCommand ? "CommandName" : "QueryName");
            var code = prop?.GetValue(uninitialized) as string;

            if (string.IsNullOrWhiteSpace(code) || !PermissionCatalog.KnownCodes.Contains(code))
            {
                missing.Add($"{opType.Name} => '{code ?? "<null>"}'");
            }
        }

        Assert.True(
            missing.Count == 0,
            $"All CommandName/QueryName codes must be registered in PermissionCatalog: {string.Join(", ", missing)}");
    }
}
