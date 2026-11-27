using EduQuest.Domain.Core.Departments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Core;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments", "core");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("department_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => DepartmentBusinessId.Create(s))
            .IsRequired();

        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.ParentDepartmentId).HasColumnName("parent_department_id");
        builder.Property(x => x.HeadEmployeeId).HasColumnName("head_employee_id");

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_departments_business_id");
        builder.HasIndex(x => new { x.Name, x.Id }).HasDatabaseName("ix_departments_name_cursor");
    }
}
