using EduQuest.Domain.Governance.SafeRestore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Governance;

public sealed class RecordVersionConfiguration : IEntityTypeConfiguration<RecordVersion>
{
    public void Configure(EntityTypeBuilder<RecordVersion> builder)
    {
        builder.ToTable("record_versions", "governance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.VersionNumber).HasColumnName("version_number").IsRequired();
        builder.Property(x => x.EntityRowVersion).HasColumnName("entity_row_version").IsRequired();
        builder.Property(x => x.SnapshotJson).HasColumnName("snapshot_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.SourceAuditEventId).HasColumnName("source_audit_event_id").IsRequired();
        builder.Property(x => x.CapturedByActorId).HasColumnName("captured_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.CapturedAtUtc).HasColumnName("captured_at_utc").IsRequired();

        builder.HasIndex(x => new { x.EntityType, x.EntityId, x.VersionNumber })
            .IsUnique()
            .HasDatabaseName("ux_record_versions_entity_version");
    }
}
