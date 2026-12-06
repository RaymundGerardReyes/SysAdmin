using EduQuest.Domain.Notifications.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Notifications;

public sealed class EmployeeChatIdentityConfiguration : IEntityTypeConfiguration<EmployeeChatIdentity>
{
    public void Configure(EntityTypeBuilder<EmployeeChatIdentity> builder)
    {
        builder.ToTable("employee_chat_identities", "notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.EmployeeId).HasColumnName("employee_id").IsRequired();
        builder.Property(x => x.GoogleChatUserResourceName)
            .HasColumnName("google_chat_user_resource_name")
            .HasMaxLength(80)
            .IsRequired();
        builder.Property(x => x.DirectMessageSpaceName)
            .HasColumnName("direct_message_space_name")
            .HasMaxLength(128);
        builder.Property(x => x.ResolutionSource)
            .HasColumnName("resolution_source")
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(x => x.VerifiedAtUtc).HasColumnName("verified_at_utc").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");

        builder.HasIndex(x => x.EmployeeId)
            .IsUnique()
            .HasDatabaseName("ux_employee_chat_identities_employee_id");

        builder.HasIndex(x => x.GoogleChatUserResourceName)
            .IsUnique()
            .HasDatabaseName("ux_employee_chat_identities_chat_user");
    }
}
