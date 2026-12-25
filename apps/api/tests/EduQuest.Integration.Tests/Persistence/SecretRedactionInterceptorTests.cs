using EduQuest.Infrastructure.Persistence.Interceptors;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EduQuest.Integration.Tests.Persistence;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class SecretRedactionInterceptorTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task SecretRedactionAuditInterceptor_ShouldScrubSensitiveJsonAndJwts_InGovernanceSchema()
    {
        await using (var createCmd = fixture.DataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS governance.redaction_probe (
                id uuid PRIMARY KEY,
                payload_json text NOT NULL,
                notes text NOT NULL
            );
            TRUNCATE TABLE governance.redaction_probe;
            """))
        {
            await createCmd.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<GovernanceProbeDbContext>()
            .UseNpgsql(fixture.DataSource)
            .AddInterceptors(new SecretRedactionAuditInterceptor())
            .Options;

        var id = Guid.CreateVersion7();

        await using (var writeDb = new GovernanceProbeDbContext(options))
        {
            writeDb.Probes.Add(new GovernanceProbeEntity
            {
                Id = id,
                PayloadJson = """{"email":"staff@eduquest.internal","client_secret":"super-secret-123","apiKey":"live_key_999"}""",
                Notes = "Attempted header Bearer eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxMjMifQ.signature_part_xyz"
            });
            await writeDb.SaveChangesAsync();
        }

        await using var readDb = new GovernanceProbeDbContext(options);
        var persisted = await readDb.Probes.AsNoTracking().SingleAsync(x => x.Id == id);

        Assert.DoesNotContain("super-secret-123", persisted.PayloadJson, StringComparison.Ordinal);
        Assert.DoesNotContain("live_key_999", persisted.PayloadJson, StringComparison.Ordinal);
        Assert.Contains("\"client_secret\":\"[REDACTED]\"", persisted.PayloadJson, StringComparison.Ordinal);
        Assert.Contains("\"email\":\"staff@eduquest.internal\"", persisted.PayloadJson, StringComparison.Ordinal);

        Assert.DoesNotContain("eyJhbGciOiJSUzI1NiJ9", persisted.Notes, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", persisted.Notes, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SecretRedactionAuditInterceptor_ShouldPreserveValidVaultReferences_WhileScrubbingRawSecrets()
    {
        await using (var createCmd = fixture.DataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS governance.redaction_probe (
                id uuid PRIMARY KEY,
                payload_json text NOT NULL,
                notes text NOT NULL
            );
            TRUNCATE TABLE governance.redaction_probe;
            """))
        {
            await createCmd.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<GovernanceProbeDbContext>()
            .UseNpgsql(fixture.DataSource)
            .AddInterceptors(new SecretRedactionAuditInterceptor())
            .Options;

        var validId = Guid.CreateVersion7();
        var rawSecretId = Guid.CreateVersion7();

        await using (var writeDb = new GovernanceProbeDbContext(options))
        {
            writeDb.Probes.AddRange(
                new GovernanceProbeEntity
                {
                    Id = validId,
                    PayloadJson = """{"CredentialVaultRef":"dotenvx://SVC_GITHUB_TOKEN","DisplayLabel":"GitHub"}""",
                    Notes = """{"CredentialVaultRef":null}"""
                },
                new GovernanceProbeEntity
                {
                    Id = rawSecretId,
                    PayloadJson = """{"CredentialVaultRef":"raw-leaked-password-123!","DisplayLabel":"Bad"}""",
                    Notes = "clean"
                });
            await writeDb.SaveChangesAsync();
        }

        await using var readDb = new GovernanceProbeDbContext(options);
        var validRow = await readDb.Probes.AsNoTracking().SingleAsync(x => x.Id == validId);
        var badRow = await readDb.Probes.AsNoTracking().SingleAsync(x => x.Id == rawSecretId);

        Assert.Contains("\"CredentialVaultRef\":\"dotenvx://SVC_GITHUB_TOKEN\"", validRow.PayloadJson, StringComparison.Ordinal);
        Assert.Contains("\"CredentialVaultRef\":null", validRow.Notes, StringComparison.Ordinal);
        Assert.DoesNotContain("raw-leaked-password-123!", badRow.PayloadJson, StringComparison.Ordinal);
        Assert.Contains("\"CredentialVaultRef\":\"[REDACTED]\"", badRow.PayloadJson, StringComparison.Ordinal);
    }

    private sealed class GovernanceProbeEntity
    {
        public Guid Id { get; init; }
        public required string PayloadJson { get; set; }
        public required string Notes { get; set; }
    }

    private sealed class GovernanceProbeDbContext(DbContextOptions<GovernanceProbeDbContext> options)
        : DbContext(options)
    {
        public DbSet<GovernanceProbeEntity> Probes => Set<GovernanceProbeEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<GovernanceProbeEntity>(b =>
            {
                b.ToTable("redaction_probe", "governance");
                b.HasKey(x => x.Id);
                b.Property(x => x.Id).HasColumnName("id");
                b.Property(x => x.PayloadJson).HasColumnName("payload_json");
                b.Property(x => x.Notes).HasColumnName("notes");
            });
        }
    }
}
