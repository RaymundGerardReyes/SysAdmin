using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Access;

public sealed class AccessAssignmentConfiguration : IEntityTypeConfiguration<AccessAssignment>
{
    public void Configure(EntityTypeBuilder<AccessAssignment> builder)
    {
        builder.ToTable("access_assignments", "access");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ServiceId).HasColumnName("service_id").IsRequired();
        builder.Property(x => x.ServiceAccountId).HasColumnName("service_account_id").IsRequired();
        builder.Property(x => x.EmployeeId).HasColumnName("employee_id").IsRequired();
        builder.Property(x => x.AccessRole).HasColumnName("access_role").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.GrantedAtUtc).HasColumnName("granted_at_utc").IsRequired();
        builder.Property(x => x.GrantedByActorId).HasColumnName("granted_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.RemovedAtUtc).HasColumnName("removed_at_utc");
        builder.Property(x => x.RemovedByActorId).HasColumnName("removed_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.RemovalReason).HasColumnName("removal_reason").HasMaxLength(500);
        builder.Property(x => x.OffboardingNote).HasColumnName("offboarding_note").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ServiceAccount>()
            .WithMany()
            .HasForeignKey(x => x.ServiceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ServiceAccountId, x.EmployeeId })
            .IsUnique()
            .HasFilter("status <> 3")
            .HasDatabaseName("ux_access_assignments_active_seat");

        builder.HasIndex(x => new { x.EmployeeId, x.Status })
            .HasDatabaseName("ix_access_assignments_employee_status");
    }
}
