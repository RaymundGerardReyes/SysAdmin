using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Sessions;
using EduQuest.Domain.Identity.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Identity;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("application_users", "identity");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("user_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => UserBusinessId.Create(s))
            .IsRequired();

        builder.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(320).IsRequired();
        builder.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.LinkedEmployeeId).HasColumnName("linked_employee_id");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.RegistryDesiredStatus).HasColumnName("registry_desired_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.EmploymentStanding).HasColumnName("employment_standing").HasConversion<int>().IsRequired();

        builder.Property(x => x.CredentialVaultRef)
            .HasColumnName("credential_vault_ref")
            .HasMaxLength(256)
            .HasConversion(
                v => v == null ? null : v.ReferenceUri,
                s => string.IsNullOrWhiteSpace(s) ? null : CredentialVaultReference.Create(s));

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.RoleIds);
        builder.Ignore(x => x.DomainEvents);

        builder.HasOne(x => x.GoogleIdentity)
            .WithOne()
            .HasForeignKey<ExternalIdentity>(x => x.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Sessions)
            .WithOne()
            .HasForeignKey(x => x.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Sessions).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_application_users_business_id");
        builder.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName("ux_application_users_email");
        builder.HasIndex(x => x.LinkedEmployeeId).HasDatabaseName("ix_application_users_linked_employee_id").HasFilter("linked_employee_id IS NOT NULL");
    }
}
