using EduQuest.Domain.Identity.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Identity;

public sealed class ApplicationSessionConfiguration : IEntityTypeConfiguration<ApplicationSession>
{
    public void Configure(EntityTypeBuilder<ApplicationSession> builder)
    {
        builder.ToTable("application_sessions", "identity");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApplicationUserId).HasColumnName("application_user_id").IsRequired();
        builder.Property(x => x.ClientIpAddress).HasColumnName("client_ip_address").HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasColumnName("user_agent").HasMaxLength(512);
        builder.Property(x => x.IssuedAtUtc).HasColumnName("issued_at_utc").IsRequired();
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        builder.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        builder.Property(x => x.RevocationReason).HasColumnName("revocation_reason").HasMaxLength(500);
        builder.Property(x => x.RevokedByActorId).HasColumnName("revoked_by_actor_id").HasMaxLength(128);

        // Fast active-session lookup index for SessionRevocationValidationMiddleware.
        builder.HasIndex(x => new { x.ApplicationUserId, x.ExpiresAtUtc })
            .HasDatabaseName("ix_application_sessions_active_user")
            .HasFilter("revoked_at_utc IS NULL");
    }
}
