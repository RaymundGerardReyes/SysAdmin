using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Billing;

public sealed class PurchaseRequestProfileConfiguration : IEntityTypeConfiguration<PurchaseRequestProfile>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestProfile> builder)
    {
        builder.ToTable("purchase_request_profiles", "billing");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.SubscriptionId).HasColumnName("subscription_id").IsRequired();
        builder.Property(x => x.CategoryName).HasColumnName("category_name").HasMaxLength(150);
        builder.Property(x => x.SupplierName).HasColumnName("supplier_name").HasMaxLength(150);
        builder.Property(x => x.SupplierAddress).HasColumnName("supplier_address").HasMaxLength(300);
        builder.Property(x => x.VatStatus).HasColumnName("vat_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.ReminderDays).HasColumnName("reminder_days");
        builder.Property(x => x.RequestDays).HasColumnName("request_days");
        builder.Property(x => x.CreateAutomatically).HasColumnName("create_automatically").IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Subscription>()
            .WithOne()
            .HasForeignKey<PurchaseRequestProfile>(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.SubscriptionId)
            .IsUnique()
            .HasDatabaseName("ux_purchase_request_profiles_subscription_id");
    }
}
