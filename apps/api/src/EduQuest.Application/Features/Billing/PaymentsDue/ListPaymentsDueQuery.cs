using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.PaymentsDue;

public sealed record ListPaymentsDueQuery : IQuery<PaymentsDueDto>
{
    public string QueryName => "Billing.ListPaymentsDue";
    public string? TargetEntityType => nameof(Subscription);
}

public sealed class ListPaymentsDueHandler(IPaymentsDueReader reader, TimeProvider timeProvider)
    : IQueryHandler<ListPaymentsDueQuery, PaymentsDueDto>
{
    public async Task<Result<PaymentsDueDto>> HandleAsync(ListPaymentsDueQuery query, CancellationToken ct) =>
        PaymentsDueBuilder.Build(await reader.ReadAsync(ct), PurchaseRequestReadiness.TodayInManila(timeProvider));
}
