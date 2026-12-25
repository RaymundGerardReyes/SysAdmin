using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Identity;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions", "identity");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Module).HasColumnName("module").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_permissions_code");
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions", "identity");
        builder.HasKey(x => new { x.RoleId, x.PermissionId });

        builder.Property(x => x.RoleId).HasColumnName("role_id");
        builder.Property(x => x.PermissionId).HasColumnName("permission_id");

        builder.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ResourcePolicyConfiguration : IEntityTypeConfiguration<ResourcePolicy>
{
    public void Configure(EntityTypeBuilder<ResourcePolicy> builder)
    {
        builder.ToTable("resource_policies", "identity");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApplicationUserId).HasColumnName("application_user_id").IsRequired();
        builder.Property(x => x.OperationCode).HasColumnName("operation_code").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ResourceType).HasColumnName("resource_type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResourceIdPattern).HasColumnName("resource_id_pattern").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Effect).HasColumnName("effect").HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.ApplicationUserId, x.OperationCode, x.ResourceType })
            .HasDatabaseName("ix_resource_policies_user_op_type");
    }
}
