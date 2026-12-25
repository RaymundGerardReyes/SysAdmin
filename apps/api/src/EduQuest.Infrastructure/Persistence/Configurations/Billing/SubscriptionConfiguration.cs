using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations.Billing;

public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", "billing");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.BusinessId)
            .HasColumnName("subscription_business_id")
            .HasMaxLength(32)
            .HasConversion(v => v.Value, s => SubscriptionBusinessId.Create(s))
            .IsRequired();

        builder.Property(x => x.ServiceId).HasColumnName("service_id").IsRequired();
        builder.Property(x => x.PlanName).HasColumnName("plan_name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cycle).HasColumnName("cycle").HasConversion<int>().IsRequired();
        builder.Property(x => x.ExpectedAmount).HasColumnName("expected_amount").HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(x => x.VerificationStatus).HasColumnName("verification_status").HasConversion<int>().IsRequired();
        builder.Property(x => x.VerifiedNextDueDate).HasColumnName("verified_next_due_date");
        builder.Property(x => x.VerifiedAtUtc).HasColumnName("verified_at_utc");
        builder.Property(x => x.VerifiedByActorId).HasColumnName("verified_by_actor_id").HasMaxLength(128);
        builder.Property(x => x.VerificationNotes).HasColumnName("verification_notes").HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.CreatedByActorId).HasColumnName("created_by_actor_id").HasMaxLength(128).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(x => x.UpdatedByActorId).HasColumnName("updated_by_actor_id").HasMaxLength(128);

        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Service>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BusinessId).IsUnique().HasDatabaseName("ux_subscriptions_business_id");
        builder.HasIndex(x => new { x.ServiceId, x.Status }).HasDatabaseName("ix_subscriptions_service_status");
        builder.HasIndex(x => new { x.Status, x.VerifiedNextDueDate }).HasDatabaseName("ix_subscriptions_status_verified_due");
    }
}
