using EduQuest.Domain.Access.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Access;

public sealed class ServiceAccountPasswordConfiguration : IEntityTypeConfiguration<ServiceAccountPassword>
{
    public void Configure(EntityTypeBuilder<ServiceAccountPassword> builder)
    {
        builder.ToTable("service_account_passwords", "access");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("service_account_id").ValueGeneratedNever();
        builder.Property(x => x.PasswordVersion).HasColumnName("password_version").IsRequired();
        builder.Property(x => x.Ciphertext).HasColumnName("ciphertext").IsRequired();
        builder.Property(x => x.Nonce).HasColumnName("nonce").HasMaxLength(12).IsRequired();
        builder.Property(x => x.Tag).HasColumnName("tag").HasMaxLength(16).IsRequired();
        builder.Property(x => x.KeyVersion).HasColumnName("key_version").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasOne<ServiceAccount>()
            .WithOne()
            .HasForeignKey<ServiceAccountPassword>(x => x.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
