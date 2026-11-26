using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EduQuest.Migrations;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EduQuestDbContext>
{
    public EduQuestDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("EDUQUEST_DB_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "EDUQUEST_DB_CONNECTION_STRING must be set (e.g., via 'dotenvx run -- dotnet ef ...') to generate or apply migrations.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<EduQuestDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.GetName().Name);
            npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
        });

        return new EduQuestDbContext(optionsBuilder.Options);
    }
}
