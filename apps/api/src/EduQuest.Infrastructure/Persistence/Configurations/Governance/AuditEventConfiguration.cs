using EduQuest.Domain.Governance.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Governance;

public sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events", "governance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.CommandName).HasColumnName("command_name").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ActionType).HasColumnName("action_type").HasConversion<int>().IsRequired();
        builder.Property(x => x.ActorType).HasColumnName("actor_type").HasConversion<int>().IsRequired();
        builder.Property(x => x.ActorId).HasColumnName("actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ResultStatus).HasColumnName("result_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.CorrelationId).HasColumnName("correlation_id").HasMaxLength(64).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ClientIpAddress).HasColumnName("client_ip_address").HasMaxLength(64);
        builder.Property(x => x.TargetEntityType).HasColumnName("target_entity_type").HasMaxLength(64);
        builder.Property(x => x.TargetEntityId).HasColumnName("target_entity_id").HasMaxLength(128);
        builder.Property(x => x.AuditReason).HasColumnName("audit_reason").HasMaxLength(500);
        builder.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(128);
        builder.Property(x => x.ErrorMessage).HasColumnName("error_message").HasMaxLength(1000);
        builder.Property(x => x.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

        builder.HasMany(x => x.Changes)
            .WithOne()
            .HasForeignKey(x => x.AuditEventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Changes).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Keyset cursor pagination index (OccurredAtUtc DESC, Id DESC)
        builder.HasIndex(x => new { x.OccurredAtUtc, x.Id })
            .IsDescending(true, true)
            .HasDatabaseName("ix_audit_events_occurred_cursor");

        builder.HasIndex(x => new { x.TargetEntityType, x.TargetEntityId, x.OccurredAtUtc })
            .HasDatabaseName("ix_audit_events_target_entity");
    }
}
