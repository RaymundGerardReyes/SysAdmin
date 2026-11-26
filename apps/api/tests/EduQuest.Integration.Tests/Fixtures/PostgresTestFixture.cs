using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace EduQuest.Integration.Tests.Fixtures;

public sealed class PostgresTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("eduquest_test")
        .WithUsername("eduquest_migrator")
        .WithPassword("test_only_password")
        .Build();

    public string ConnectionString => _container.GetConnectionString();
    public NpgsqlDataSource DataSource { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        DataSource = new NpgsqlDataSourceBuilder(ConnectionString).Build();

        // Ensure module schemas exist before applying migrations/model creation.
        await using (var cmd = DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS outbox; CREATE SCHEMA IF NOT EXISTS governance; CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS core; CREATE SCHEMA IF NOT EXISTS access; CREATE SCHEMA IF NOT EXISTS billing;"))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<EduQuestDbContext>()
            .UseNpgsql(DataSource, o => o.MigrationsAssembly("EduQuest.Migrations"))
            .Options;

        await using var db = new EduQuestDbContext(options);
        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
    }

    public async Task ResetOutboxTablesAsync()
    {
        await using var cmd = DataSource.CreateCommand(
            "TRUNCATE TABLE outbox.idempotency_records, outbox.outbox_messages;");
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await DataSource.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresIntegrationCollection : ICollectionFixture<PostgresTestFixture>
{
    public const string Name = "PostgresIntegration";
}
