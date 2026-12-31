using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PurchaseRequestProfile> PurchaseRequestProfiles => Set<PurchaseRequestProfile>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
}
