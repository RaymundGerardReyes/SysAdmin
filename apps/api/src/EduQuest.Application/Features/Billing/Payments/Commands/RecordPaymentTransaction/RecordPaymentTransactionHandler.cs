using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;

public sealed class RecordPaymentTransactionHandler(
    IPaymentRepository paymentRepository,
    ISubscriptionRepository subscriptionRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RecordPaymentTransactionCommand, PaymentRecordedDto>
{
    public async Task<Result<PaymentRecordedDto>> HandleAsync(
        RecordPaymentTransactionCommand command,
        CancellationToken ct)
    {
        var businessId = string.IsNullOrWhiteSpace(command.BusinessId)
            ? await paymentRepository.NextBusinessIdAsync(ct)
            : PaymentBusinessId.Create(command.BusinessId);
        if (await paymentRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("PAYMENT_BUSINESS_ID_EXISTS", $"Payment '{businessId.Value}' already exists.");
        }

        var subscription = await subscriptionRepository.GetByIdAsync(command.SubscriptionId, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Target subscription was not found.");
        }

        var dueRule = new UnverifiedDueDateCannotBeMarkedPaidRule(
            subscription.VerificationStatus,
            subscription.VerifiedNextDueDate);
        if (dueRule.IsBroken())
        {
            return Error.BusinessRule(dueRule.Code, dueRule.Message);
        }

        var money = Money.CreatePositive(command.Amount, command.CurrencyCode);
        var period = BillingPeriod.Create(command.PeriodStartDate, command.PeriodEndDate);

        var payment = Payment.Record(
            businessId,
            subscription,
            money,
            period,
            command.PaidOnDate,
            command.PaymentMethod,
            command.ReferenceNumber,
            actorContext.ActorId,
            timeProvider.GetUtcNow());

        await paymentRepository.AddAsync(payment, ct);

        return new PaymentRecordedDto(
            payment.Id,
            payment.BusinessId.Value,
            payment.SubscriptionId,
            payment.Amount.Amount,
            payment.Amount.CurrencyCode,
            payment.PaidOnDate,
            payment.EntryStatus.ToString(),
            payment.RowVersion);
    }
}
