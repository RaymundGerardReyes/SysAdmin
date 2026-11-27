using EduQuest.Domain.Notifications.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationRuleConfiguration : IEntityTypeConfiguration<NotificationRule>
{
    public void Configure(EntityTypeBuilder<NotificationRule> builder)
    {
        builder.ToTable("notification_rules", "notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.TriggerType).HasColumnName("trigger_type").HasConversion<int>().IsRequired();
        builder.Property(x => x.LeadDays).HasColumnName("lead_days");
        builder.Property(x => x.Severity).HasColumnName("severity").HasConversion<int>().IsRequired();
        builder.Property(x => x.TargetRoleOrScope).HasColumnName("target_role_or_scope").HasMaxLength(80).IsRequired();
        builder.Property(x => x.IsEnabled).HasColumnName("is_enabled").IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_notification_rules_code");
        builder.HasIndex(x => new { x.TriggerType, x.IsEnabled }).HasDatabaseName("ix_notification_rules_trigger_enabled");
    }
}
