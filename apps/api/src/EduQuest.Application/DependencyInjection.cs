using System.Reflection;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Behaviors;
using EduQuest.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EduQuest.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddEduQuestApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddEduQuestApplicationPipeline();

        RegisterHandlers(services, assembly, typeof(IControlledCommandHandler<,>));
        RegisterHandlers(services, assembly, typeof(IQueryHandler<,>));

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }

    public static IServiceCollection AddEduQuestApplicationPipeline(this IServiceCollection services)
    {
        services.AddScoped<ApplicationDispatcher>();
        services.AddScoped<ICommandDispatcher>(sp => sp.GetRequiredService<ApplicationDispatcher>());
        services.AddScoped<IQueryDispatcher>(sp => sp.GetRequiredService<ApplicationDispatcher>());

        // Query pipeline (Stages 4 -> 5 ONLY; never enters write/transaction behaviors)
        services.AddScoped(typeof(IQueryBehavior<,>), typeof(ServerAuthorizationQueryBehavior<,>));
        services.AddScoped(typeof(IQueryBehavior<,>), typeof(UnderstandableValidationQueryBehavior<,>));

        // Command pipeline (Exact non-negotiable order: Stages 4 -> 5 -> 6 -> 7 -> 8 -> 9)
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(ServerAuthorizationCommandBehavior<,>));
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(UnderstandableValidationCommandBehavior<,>));
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(IdempotencyBehavior<,>));
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(ContractAndQualityGateBehavior<,>));
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(TransactionalAuditBehavior<,>));
        services.AddScoped(typeof(ICommandBehavior<,>), typeof(OptimisticConcurrencyBehavior<,>));

        return services;
    }

    private static void RegisterHandlers(
        IServiceCollection services,
        Assembly assembly,
        Type openGenericHandlerInterface)
    {
        var handlerTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false });

        foreach (var implementationType in handlerTypes)
        {
            var matchingInterfaces = implementationType
                .GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGenericHandlerInterface);

            foreach (var serviceInterface in matchingInterfaces)
            {
                services.AddScoped(serviceInterface, implementationType);
            }
        }
    }
}
