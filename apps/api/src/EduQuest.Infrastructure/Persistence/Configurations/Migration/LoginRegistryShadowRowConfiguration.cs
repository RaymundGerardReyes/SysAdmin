using EduQuest.Domain.Migration.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Migration;

public sealed class LoginRegistryShadowRowConfiguration : IEntityTypeConfiguration<LoginRegistryShadowRow>
{
    public void Configure(EntityTypeBuilder<LoginRegistryShadowRow> builder)
    {
        builder.ToTable("login_registry_shadow_rows", "migration");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(320).IsRequired();
        builder.Property(x => x.UserBusinessId).HasColumnName("user_business_id").HasMaxLength(32).IsRequired();
        builder.Property(x => x.SheetDesiredEnabled).HasColumnName("sheet_desired_enabled").IsRequired();
        builder.Property(x => x.RowContentHash).HasColumnName("row_content_hash").HasMaxLength(128).IsRequired();
        builder.Property(x => x.LastObservedAtUtc).HasColumnName("last_observed_at_utc").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName("ux_login_registry_shadow_rows_email");
        builder.HasIndex(x => x.LastObservedAtUtc).IsDescending().HasDatabaseName("ix_login_registry_shadow_rows_last_observed");
    }
}
