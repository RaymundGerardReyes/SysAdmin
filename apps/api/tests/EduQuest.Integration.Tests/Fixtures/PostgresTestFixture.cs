using DotNet.Testcontainers.Builders;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace EduQuest.Integration.Tests.Fixtures;

public sealed class PostgresTestFixture : IAsyncLifetime
{
    public const string AdminConnectionEnvVar = "EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING";

    private PostgreSqlContainer? _container;
    private string? _adminConnectionString;
    private string? _ephemeralDatabaseName;

    public string ConnectionString { get; private set; } = string.Empty;
    public NpgsqlDataSource DataSource { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        ConnectionString = await ProvisionDatabaseAsync();
        DataSource = new NpgsqlDataSourceBuilder(ConnectionString).Build();

        await EnsureSchemasAndRoleAsync();
        await ApplyMigrationsAsync();
        await ApplyLeastPrivilegeGrantsAsync();
    }

    private async Task<string> ProvisionDatabaseAsync()
    {
        var externalAdminConn = Environment.GetEnvironmentVariable(AdminConnectionEnvVar);
        if (!string.IsNullOrWhiteSpace(externalAdminConn))
        {
            _adminConnectionString = externalAdminConn;
            var candidateDb = $"eduquest_it_{Guid.CreateVersion7():N}";

            await using (var adminDs = NpgsqlDataSource.Create(_adminConnectionString))
            await using (var createDbCmd = adminDs.CreateCommand($"CREATE DATABASE \"{candidateDb}\";"))
            {
                try
                {
                    await createDbCmd.ExecuteNonQueryAsync();
                }
                catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InsufficientPrivilege)
                {
                    var role = new NpgsqlConnectionStringBuilder(_adminConnectionString).Username;
                    throw new InvalidOperationException(
                        $"'{AdminConnectionEnvVar}' connected as role '{role}', which lacks CREATEDB/superuser privileges (42501). " +
                        "Configure a PostgreSQL admin/superuser role (e.g., Database=postgres;Username=postgres;Password=<postgres_password>) " +
                        "— never the least-privilege runtime role 'eduquest_app'.",
                        ex);
                }
            }

            _ephemeralDatabaseName = candidateDb;

            var csb = new NpgsqlConnectionStringBuilder(_adminConnectionString)
            {
                Database = _ephemeralDatabaseName
            };
            return csb.ConnectionString;
        }

        try
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine")
                .WithDatabase("eduquest_test")
                .WithUsername("eduquest_migrator")
                .WithPassword("test_only_password")
                .Build();

            await _container.StartAsync();
            return _container.GetConnectionString();
        }
        catch (DockerUnavailableException ex)
        {
            throw new InvalidOperationException(
                "PostgreSQL integration tests require either a running Docker daemon (Docker Desktop) " +
                $"or an admin PostgreSQL connection string in '{AdminConnectionEnvVar}' " +
                "(e.g., Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=<pw>). " +
                "To run only no-Docker unit tests, pass: " +
                "--filter \"FullyQualifiedName~UnitTests|FullyQualifiedName~NoticeSenderTests|FullyQualifiedName~RetentionOptionsTests\".",
                ex);
        }
    }

    private async Task EnsureSchemasAndRoleAsync()
    {
        // Ensure least-privilege eduquest_app role and all module schemas exist before applying migrations.
        await using var cmd = DataSource.CreateCommand("""
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
                CREATE ROLE eduquest_app NOLOGIN;
              END IF;
            END
            $$;
            CREATE SCHEMA IF NOT EXISTS outbox;
            CREATE SCHEMA IF NOT EXISTS governance;
            CREATE SCHEMA IF NOT EXISTS identity;
            CREATE SCHEMA IF NOT EXISTS core;
            CREATE SCHEMA IF NOT EXISTS access;
            CREATE SCHEMA IF NOT EXISTS billing;
            CREATE SCHEMA IF NOT EXISTS notifications;
            CREATE SCHEMA IF NOT EXISTS migration;
            GRANT USAGE ON SCHEMA outbox, governance, identity, core, access, billing, notifications, migration TO eduquest_app;
            """);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task ApplyMigrationsAsync()
    {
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

    private async Task ApplyLeastPrivilegeGrantsAsync()
    {
        // Apply default least-privilege table & sequence grants so tests can SET LOCAL ROLE eduquest_app
        // to verify append-only protection and server-side sequence generation.
        await using var grantCmd = DataSource.CreateCommand("""
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA outbox, identity, core, access, billing, notifications, migration TO eduquest_app;
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA core, identity, access, billing TO eduquest_app;
            GRANT SELECT, INSERT ON ALL TABLES IN SCHEMA governance TO eduquest_app;
            GRANT UPDATE ON governance.document_section_visibility TO eduquest_app;
            REVOKE UPDATE, DELETE, TRUNCATE ON governance.audit_events, governance.audit_changes, governance.record_versions FROM eduquest_app;
            GRANT UPDATE (id) ON governance.audit_events TO eduquest_app;
            REVOKE UPDATE, DELETE, TRUNCATE ON billing.payments FROM eduquest_app;
            """);
        await grantCmd.ExecuteNonQueryAsync();
    }

    public async Task ResetOutboxTablesAsync()
    {
        await using var cmd = DataSource.CreateCommand(
            "TRUNCATE TABLE outbox.idempotency_records, outbox.outbox_messages;");
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (DataSource is not null) { await DataSource.DisposeAsync(); }

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        else if (!string.IsNullOrWhiteSpace(_adminConnectionString) && !string.IsNullOrWhiteSpace(_ephemeralDatabaseName))
        {
            NpgsqlConnection.ClearAllPools();
            await using var adminDs = NpgsqlDataSource.Create(_adminConnectionString);
            await using (var termCmd = adminDs.CreateCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @dbName AND pid <> pg_backend_pid();"))
            {
                termCmd.Parameters.AddWithValue("dbName", _ephemeralDatabaseName);
                await termCmd.ExecuteNonQueryAsync();
            }
            await using (var dropCmd = adminDs.CreateCommand($"DROP DATABASE IF EXISTS \"{_ephemeralDatabaseName}\";"))
            {
                await dropCmd.ExecuteNonQueryAsync();
            }
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresIntegrationCollection : ICollectionFixture<PostgresTestFixture>
{
    public const string Name = "PostgresIntegration";
}
