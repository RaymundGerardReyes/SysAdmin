using EduQuest.Domain.Notifications.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", "notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.DeduplicationKey)
            .HasColumnName("deduplication_key")
            .HasMaxLength(192)
            .HasConversion(v => v.Value, s => DeduplicationKey.Create(s))
            .IsRequired();

        builder.Property(x => x.RuleCode).HasColumnName("rule_code").HasMaxLength(64);
        builder.Property(x => x.TriggerType).HasColumnName("trigger_type").HasConversion<int>().IsRequired();
        builder.Property(x => x.Severity).HasColumnName("severity").HasConversion<int>().IsRequired();
        builder.Property(x => x.RecipientScope).HasColumnName("recipient_scope").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Message).HasColumnName("message").HasMaxLength(1000).IsRequired();
        builder.Property(x => x.SubjectEntityType).HasColumnName("subject_entity_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.SubjectEntityId).HasColumnName("subject_entity_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ActionRoute).HasColumnName("action_route").HasMaxLength(256).IsRequired();
        builder.Property(x => x.IsRead).HasColumnName("is_read").IsRequired();
        builder.Property(x => x.ReadAtUtc).HasColumnName("read_at_utc");
        builder.Property(x => x.ReadByActorId).HasColumnName("read_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.IsDismissed).HasColumnName("is_dismissed").IsRequired();
        builder.Property(x => x.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasMany(x => x.Deliveries)
            .WithOne()
            .HasForeignKey(d => d.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Deliveries).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.DeduplicationKey).IsUnique().HasDatabaseName("ux_notifications_dedup_key");
        builder.HasIndex(x => new { x.RecipientScope, x.IsDismissed, x.OccurredAtUtc, x.Id })
            .HasDatabaseName("ix_notifications_inbox_cursor");
    }
}
