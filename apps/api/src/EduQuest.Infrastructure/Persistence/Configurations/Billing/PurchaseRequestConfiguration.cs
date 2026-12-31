using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Billing;

public sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.ToTable("purchase_requests", "billing");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId).HasColumnName("purchase_request_business_id").HasMaxLength(32).IsRequired();
        builder.Property(x => x.SubscriptionId).HasColumnName("subscription_id").IsRequired();
        builder.Property(x => x.DueDate).HasColumnName("due_date").IsRequired();
        builder.Property(x => x.PeriodKey).HasColumnName("period_key").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(50).IsRequired();

        builder.Property(x => x.ServiceName).HasColumnName("service_name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.PlanName).HasColumnName("plan_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cycle).HasColumnName("cycle").HasConversion<int>().IsRequired();
        builder.Property(x => x.Amount).HasColumnName("amount").HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3).IsRequired();
        builder.Property(x => x.CategoryName).HasColumnName("category_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.SupplierName).HasColumnName("supplier_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.SupplierAddress).HasColumnName("supplier_address").HasMaxLength(300);
        builder.Property(x => x.VatStatus).HasColumnName("vat_status").HasConversion<int>().IsRequired();

        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.ZohoRequestId).HasColumnName("zoho_request_id").HasMaxLength(64);
        builder.Property(x => x.ZohoRequestNumber).HasColumnName("zoho_request_number").HasMaxLength(64);
        builder.Property(x => x.StatusReason).HasColumnName("status_reason").HasMaxLength(500);
        builder.Property(x => x.AttemptCount).HasColumnName("attempt_count").IsRequired();
        builder.Property(x => x.NextAttemptAtUtc).HasColumnName("next_attempt_at_utc");
        builder.Property(x => x.LeaseUntilUtc).HasColumnName("lease_until_utc");

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);
        builder.Ignore(x => x.CanRetry);

        builder.HasOne<Subscription>()
            .WithMany()
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_purchase_requests_business_id");

        // The last line of defence against a second request. A cancelled one was never sent, so it may be replaced.
        builder.HasIndex(x => new { x.SubscriptionId, x.PeriodKey })
            .IsUnique()
            .HasFilter($"status <> {(int)PurchaseRequestStatus.Cancelled}")
            .HasDatabaseName("ux_purchase_requests_subscription_period");
        builder.HasIndex(x => new { x.Status, x.NextAttemptAtUtc }).HasDatabaseName("ix_purchase_requests_status_next");
    }
}
