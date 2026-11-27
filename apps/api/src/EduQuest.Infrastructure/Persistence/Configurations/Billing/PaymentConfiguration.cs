using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Billing;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", "billing");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("payment_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => PaymentBusinessId.Create(s))
            .IsRequired();

        builder.Property(x => x.SubscriptionId).HasColumnName("subscription_id").IsRequired();

        builder.ComplexProperty(x => x.Amount, money =>
        {
            money.Property(p => p.Amount).HasColumnName("amount").HasPrecision(18, 4).IsRequired();
            money.Property(p => p.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3).IsRequired();
        });

        builder.ComplexProperty(x => x.CoveredPeriod, period =>
        {
            period.Property(p => p.StartDate).HasColumnName("period_start_date").IsRequired();
            period.Property(p => p.EndDate).HasColumnName("period_end_date").IsRequired();
        });

        builder.Property(x => x.PaidOnDate).HasColumnName("paid_on_date").IsRequired();
        builder.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasMaxLength(80).IsRequired();
        builder.Property(x => x.ReferenceNumber).HasColumnName("reference_number").HasMaxLength(128);
        builder.Property(x => x.EntryStatus).HasColumnName("entry_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.VoidedPaymentId).HasColumnName("voided_payment_id");
        builder.Property(x => x.VoidReason).HasColumnName("void_reason").HasMaxLength(500);
        builder.Property(x => x.RecordedAtUtc).HasColumnName("recorded_at_utc").IsRequired();
        builder.Property(x => x.RecordedByActorId).HasColumnName("recorded_by_actor_id").HasMaxLength(128).IsRequired();

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Subscription>()
            .WithMany()
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_payments_business_id");
        builder.HasIndex(x => x.VoidedPaymentId)
            .IsUnique()
            .HasFilter("voided_payment_id IS NOT NULL")
            .HasDatabaseName("ux_payments_voided_payment_id");
        builder.HasIndex(x => new { x.SubscriptionId, x.PaidOnDate, x.Id })
            .HasDatabaseName("ix_payments_subscription_cursor");
    }
}
