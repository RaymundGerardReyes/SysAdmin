using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Core;

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees", "core");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("employee_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => EmployeeBusinessId.Create(s))
            .IsRequired();

        builder.ComplexProperty(x => x.Name, name =>
        {
            name.Property(p => p.FirstName).HasColumnName("first_name").HasMaxLength(100).IsRequired();
            name.Property(p => p.MiddleName).HasColumnName("middle_name").HasMaxLength(100);
            name.Property(p => p.LastName).HasColumnName("last_name").HasMaxLength(100).IsRequired();
            name.Property(p => p.Suffix).HasColumnName("suffix").HasMaxLength(32);
            name.Property(p => p.DerivedFullName).HasColumnName("derived_full_name").HasMaxLength(260).IsRequired();
            name.Property(p => p.DuplicateBlockingKey).HasColumnName("duplicate_blocking_key").HasMaxLength(220).IsRequired();
        });

        builder.Property(x => x.WorkEmail)
            .HasColumnName("work_email")
            .HasMaxLength(320)
            .HasConversion(v => v.Value, s => EmailAddress.Create(s))
            .IsRequired();

        builder.Property(x => x.DepartmentId).HasColumnName("department_id").IsRequired();
        builder.Property(x => x.JobTitle).HasColumnName("job_title").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.StartDate).HasColumnName("start_date").IsRequired();
        builder.Property(x => x.EndDate).HasColumnName("end_date");
        builder.Property(x => x.DuplicateReviewStatus).HasColumnName("duplicate_review_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.PotentialDuplicateOfEmployeeId).HasColumnName("potential_duplicate_of_employee_id");
        builder.Property(x => x.DuplicateResolutionNotes).HasColumnName("duplicate_resolution_notes").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        // Intra-module FK (Core -> Core only; zero navigation coupling to Identity)
        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_employees_business_id");
        builder.HasIndex(x => x.WorkEmail).IsUnique().HasDatabaseName("ux_employees_work_email");
        builder.HasIndex(x => x.DepartmentId).HasDatabaseName("ix_employees_department_id");
    }
}
