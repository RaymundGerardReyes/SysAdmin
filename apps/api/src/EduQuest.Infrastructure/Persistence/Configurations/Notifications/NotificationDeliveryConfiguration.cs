using EduQuest.Domain.Notifications.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.ToTable("notification_deliveries", "notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.NotificationId).HasColumnName("notification_id").IsRequired();
        builder.Property(x => x.Channel).HasColumnName("channel").HasMaxLength(32).IsRequired();
        builder.Property(x => x.AttemptNumber).HasColumnName("attempt_number").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(64);
        builder.Property(x => x.ErrorMessage).HasColumnName("error_message").HasMaxLength(500);
        builder.Property(x => x.AttemptedAtUtc).HasColumnName("attempted_at_utc").IsRequired();
        builder.Property(x => x.ExternalRequestId).HasColumnName("external_request_id");
        builder.Property(x => x.ExternalMessageId).HasColumnName("external_message_id").HasMaxLength(256);
        builder.Property(x => x.ExternalSpaceName).HasColumnName("external_space_name").HasMaxLength(128);

        builder.HasIndex(x => new { x.NotificationId, x.AttemptNumber })
            .HasDatabaseName("ix_notification_deliveries_notification_attempt");

        // Non-unique lookup index: preserves strictly append-only multi-attempt delivery history
        builder.HasIndex(x => new { x.NotificationId, x.Channel, x.ExternalRequestId })
            .HasDatabaseName("ix_notification_deliveries_notification_channel_request");
    }
}
