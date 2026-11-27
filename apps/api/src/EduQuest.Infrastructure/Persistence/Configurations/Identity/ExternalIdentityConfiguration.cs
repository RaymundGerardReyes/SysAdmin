using EduQuest.Domain.Identity.ExternalAuth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Identity;

public sealed class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentity>
{
    public void Configure(EntityTypeBuilder<ExternalIdentity> builder)
    {
        builder.ToTable("external_identities", "identity");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApplicationUserId).HasColumnName("application_user_id").IsRequired();
        builder.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(32).IsRequired();
        builder.Property(x => x.SubjectId)
            .HasColumnName("subject_id")
            .HasMaxLength(255)
            .HasConversion(v => v.Value, s => GoogleSubjectId.Create(s))
            .IsRequired();
        builder.Property(x => x.VerifiedEmail).HasColumnName("verified_email").HasMaxLength(320).IsRequired();
        builder.Property(x => x.BoundAtUtc).HasColumnName("bound_at_utc").IsRequired();
        builder.Property(x => x.ReboundAtUtc).HasColumnName("rebound_at_utc");
        builder.Property(x => x.LastAuthenticatedAtUtc).HasColumnName("last_authenticated_at_utc").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        // Database-level enforcement guaranteeing 1:1 unique Google 'sub' across all users.
        builder.HasIndex(x => new { x.Provider, x.SubjectId })
            .IsUnique()
            .HasDatabaseName("ux_external_identities_provider_subject");

        builder.HasIndex(x => x.ApplicationUserId)
            .IsUnique()
            .HasDatabaseName("ux_external_identities_user");
    }
}
