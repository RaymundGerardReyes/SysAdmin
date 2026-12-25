using EduQuest.Domain.Access.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Access;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services", "access");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("service_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => ServiceBusinessId.Create(s))
            .IsRequired();

        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Category).HasColumnName("category").HasMaxLength(80).IsRequired();
        builder.Property(x => x.ProviderVendor).HasColumnName("provider_vendor").HasMaxLength(150);
        builder.Property(x => x.PortalUrl).HasColumnName("portal_url").HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1000);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_services_business_id");
        builder.HasIndex(x => new { x.Name, x.Id }).HasDatabaseName("ix_services_name_cursor");
    }
}
