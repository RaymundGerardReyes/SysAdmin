using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Identity.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Access;

public sealed class ServiceAccountConfiguration : IEntityTypeConfiguration<ServiceAccount>
{
    public void Configure(EntityTypeBuilder<ServiceAccount> builder)
    {
        builder.ToTable("service_accounts", "access");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ServiceId).HasColumnName("service_id").IsRequired();
        builder.Property(x => x.AccountIdentifier)
            .HasColumnName("account_identifier")
            .HasMaxLength(256)
            .HasConversion(v => v.Value, s => AccountIdentifier.Create(s))
            .IsRequired();

        builder.Property(x => x.DisplayLabel).HasColumnName("display_label").HasMaxLength(150).IsRequired();
        builder.Property(x => x.IsSharedAccount).HasColumnName("is_shared_account").IsRequired();
        builder.Property(x => x.CredentialVaultRef)
            .HasColumnName("credential_vault_ref")
            .HasMaxLength(256)
            .HasConversion(
                v => v == null ? null : v.ReferenceUri,
                s => string.IsNullOrWhiteSpace(s) ? null : CredentialVaultReference.Create(s));

        builder.Property(x => x.ExternalStatus).HasColumnName("external_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.VerificationStatus).HasColumnName("verification_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.VerifiedAtUtc).HasColumnName("verified_at_utc");
        builder.Property(x => x.VerifiedByActorId).HasColumnName("verified_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.VerificationNotes).HasColumnName("verification_notes").HasMaxLength(500);
        builder.Property(x => x.StatusChangeReason).HasColumnName("status_change_reason").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ServiceId, x.AccountIdentifier })
            .IsUnique()
            .HasDatabaseName("ux_service_accounts_service_identifier");
    }
}
