using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Identity.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Access;

public sealed class CredentialReleaseConfiguration : IEntityTypeConfiguration<CredentialRelease>
{
    public void Configure(EntityTypeBuilder<CredentialRelease> builder)
    {
        builder.ToTable("credential_releases", "access");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AccessAssignmentId).HasColumnName("access_assignment_id").IsRequired();
        builder.Property(x => x.ServiceAccountId).HasColumnName("service_account_id").IsRequired();
        builder.Property(x => x.RecipientEmployeeId).HasColumnName("recipient_employee_id").IsRequired();
        builder.Property(x => x.CredentialVaultReferenceSnapshot)
            .HasColumnName("credential_vault_ref_snapshot")
            .HasMaxLength(256)
            .HasConversion(v => v.ReferenceUri, s => CredentialVaultReference.Create(s))
            .IsRequired();
        builder.Property(x => x.SecretVersionReference)
            .HasColumnName("secret_version_ref")
            .HasMaxLength(128);
        builder.Property(x => x.IssuedByActorId).HasColumnName("issued_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        builder.Property(x => x.ConsumedAtUtc).HasColumnName("consumed_at_utc");
        builder.Property(x => x.ConsumedByActorId).HasColumnName("consumed_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        builder.Property(x => x.RevokedByActorId).HasColumnName("revoked_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.RevocationReason).HasColumnName("revocation_reason").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<AccessAssignment>()
            .WithMany()
            .HasForeignKey(x => x.AccessAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ServiceAccount>()
            .WithMany()
            .HasForeignKey(x => x.ServiceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.AccessAssignmentId)
            .HasFilter("consumed_at_utc IS NULL AND revoked_at_utc IS NULL")
            .HasDatabaseName("ix_credential_releases_assignment_pending");

        builder.HasIndex(x => new { x.RecipientEmployeeId, x.ExpiresAtUtc })
            .HasFilter("consumed_at_utc IS NULL AND revoked_at_utc IS NULL")
            .HasDatabaseName("ix_credential_releases_recipient_pending");

        builder.HasIndex(x => x.ServiceAccountId)
            .HasFilter("consumed_at_utc IS NULL AND revoked_at_utc IS NULL")
            .HasDatabaseName("ix_credential_releases_account_pending");
    }
}
