using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Payments.Queries.ListPaymentHistory;

public sealed class ListPaymentHistoryHandler(IPaymentRepository paymentRepository)
    : IQueryHandler<ListPaymentHistoryQuery, CursorPage<PaymentLedgerItemDto>>
{
    public async Task<Result<CursorPage<PaymentLedgerItemDto>>> HandleAsync(
        ListPaymentHistoryQuery query,
        CancellationToken ct) =>
        Result<CursorPage<PaymentLedgerItemDto>>.Success(
            await paymentRepository.ListHistoryAsync(query.SubscriptionId, query.EntryStatus, query.Cursor, query.Limit, ct));
}
