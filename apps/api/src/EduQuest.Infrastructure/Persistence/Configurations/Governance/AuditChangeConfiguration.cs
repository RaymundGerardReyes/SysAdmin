using EduQuest.Domain.Governance.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Governance;

public sealed class AuditChangeConfiguration : IEntityTypeConfiguration<AuditChange>
{
    public void Configure(EntityTypeBuilder<AuditChange> builder)
    {
        builder.ToTable("audit_changes", "governance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AuditEventId).HasColumnName("audit_event_id").IsRequired();
        builder.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.FieldName).HasColumnName("field_name").HasMaxLength(128).IsRequired();
        builder.Property(x => x.OldValueJson).HasColumnName("old_value_json").HasColumnType("jsonb");
        builder.Property(x => x.NewValueJson).HasColumnName("new_value_json").HasColumnType("jsonb");

        builder.HasIndex(x => x.AuditEventId).HasDatabaseName("ix_audit_changes_event_id");
    }
}
