using EduQuest.Domain.Migration.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Migration;

public sealed class ContractRegistrySnapshotConfiguration : IEntityTypeConfiguration<ContractRegistrySnapshot>
{
    public void Configure(EntityTypeBuilder<ContractRegistrySnapshot> builder)
    {
        builder.ToTable("contract_registry_snapshots", "migration");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ContractKey).HasColumnName("contract_key").HasMaxLength(80).IsRequired();
        builder.Property(x => x.SheetTabName).HasColumnName("sheet_tab_name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.ContractVersion).HasColumnName("contract_version").HasMaxLength(32).IsRequired();
        builder.Property(x => x.ExpectedFingerprint)
            .HasColumnName("expected_fingerprint")
            .HasMaxLength(128)
            .HasConversion(v => v.Value, s => SchemaFingerprint.Create(s))
            .IsRequired();
        builder.Property(x => x.ObservedFingerprint)
            .HasColumnName("observed_fingerprint")
            .HasMaxLength(128)
            .HasConversion(
                v => v == null ? null : v.Value,
                s => string.IsNullOrWhiteSpace(s) ? null : SchemaFingerprint.Create(s));
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.EvaluatedAtUtc).HasColumnName("evaluated_at_utc").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.HasIndex(x => x.ContractKey).IsUnique().HasDatabaseName("ux_contract_registry_snapshots_key");
    }
}
