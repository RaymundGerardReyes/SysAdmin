using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Integrations.GoogleChat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Integrations;

public sealed class GoogleChatConnectionConfiguration : IEntityTypeConfiguration<GoogleChatConnection>
{
    public void Configure(EntityTypeBuilder<GoogleChatConnection> builder)
    {
        builder.ToTable("google_chat_connections", "integrations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApplicationUserId).HasColumnName("application_user_id").IsRequired();
        builder.Property(x => x.GoogleSubject).HasColumnName("google_subject").HasMaxLength(256).IsRequired();
        builder.Property(x => x.GoogleEmail).HasColumnName("google_email").HasMaxLength(256).IsRequired();
        builder.Property(x => x.GrantedScopes).HasColumnName("granted_scopes").HasMaxLength(2000).IsRequired();

        builder.Property(x => x.EncryptedAccessToken).HasColumnName("encrypted_access_token");
        builder.Property(x => x.AccessTokenNonce).HasColumnName("access_token_nonce").HasMaxLength(12);
        builder.Property(x => x.AccessTokenTag).HasColumnName("access_token_tag").HasMaxLength(16);
        builder.Property(x => x.AccessTokenExpiresAtUtc).HasColumnName("access_token_expires_at_utc");

        builder.Property(x => x.EncryptedRefreshToken).HasColumnName("encrypted_refresh_token");
        builder.Property(x => x.RefreshTokenNonce).HasColumnName("refresh_token_nonce").HasMaxLength(12);
        builder.Property(x => x.RefreshTokenTag).HasColumnName("refresh_token_tag").HasMaxLength(16);

        builder.Property(x => x.KeyVersion).HasColumnName("key_version").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.ConnectedAtUtc).HasColumnName("connected_at_utc").IsRequired();
        builder.Property(x => x.LastRefreshedAtUtc).HasColumnName("last_refreshed_at_utc");
        builder.Property(x => x.DisconnectedAtUtc).HasColumnName("disconnected_at_utc");

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ApplicationUserId)
            .IsUnique()
            .HasDatabaseName("ux_google_chat_connections_user_id");
    }
}
