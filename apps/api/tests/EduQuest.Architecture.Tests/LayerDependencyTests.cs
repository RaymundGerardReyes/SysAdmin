using System.Reflection;
using EduQuest.Api.Endpoints.Health;
using EduQuest.Application;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Context;
using NetArchTest.Rules;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(IBusinessRule).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(EduQuestDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(HealthEndpoints).Assembly;

    [Fact]
    public void Domain_ShouldHaveZeroDependencies_OnOuterLayersOrFrameworks()
    {
        var forbidden = new[]
        {
            "EduQuest.Application",
            "EduQuest.Infrastructure",
            "EduQuest.Migrations",
            "EduQuest.Api",
            "Microsoft.EntityFrameworkCore",
            "Npgsql",
            "Microsoft.AspNetCore",
            "Google.Apis"
        };

        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Domain layer dependency violation: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Application_ShouldHaveZeroDependencies_OnInfrastructureMigrationsApiOrDatabaseDrivers()
    {
        var forbidden = new[]
        {
            "EduQuest.Infrastructure",
            "EduQuest.Migrations",
            "EduQuest.Api",
            "Microsoft.EntityFrameworkCore",
            "Npgsql",
            "Microsoft.AspNetCore",
            "Google.Apis"
        };

        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Application layer dependency violation: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void ApiEndpoints_ShouldNeverDependDirectlyOnDbContextOrRepositories()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("EduQuest.Api.Endpoints")
            .ShouldNot()
            .HaveDependencyOnAny(
                "EduQuest.Infrastructure.Persistence.Context",
                "EduQuest.Infrastructure.Persistence.Repositories",
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"API Endpoint bypassed Application dispatcher: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApiOrMigrations()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("EduQuest.Api", "EduQuest.Migrations")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Infrastructure upward dependency violation: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }
}
