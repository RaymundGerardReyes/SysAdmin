using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Payments.Commands.VoidPaymentTransaction;

public sealed class VoidPaymentTransactionHandler(
    IPaymentRepository paymentRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<VoidPaymentTransactionCommand, PaymentVoidedDto>
{
    public async Task<Result<PaymentVoidedDto>> HandleAsync(
        VoidPaymentTransactionCommand command,
        CancellationToken ct)
    {
        var voidBusinessId = PaymentBusinessId.Create(command.VoidBusinessId);
        if (await paymentRepository.ExistsByBusinessIdAsync(voidBusinessId, ct))
        {
            return Error.Conflict("PAYMENT_BUSINESS_ID_EXISTS", $"Payment '{voidBusinessId.Value}' already exists.");
        }

        var original = await paymentRepository.GetByIdAsync(command.OriginalPaymentId, ct);
        if (original is null)
        {
            return Error.NotFound("PAYMENT_NOT_FOUND", "Original payment entry was not found.");
        }

        if (original.EntryStatus == PaymentStatus.VoidEntry)
        {
            return Error.BusinessRule("CANNOT_VOID_A_VOID_ENTRY", "Cannot void an entry that is already a compensating void.");
        }

        if (await paymentRepository.IsAlreadyVoidedAsync(original.Id, ct))
        {
            return Error.Conflict("PAYMENT_ALREADY_VOIDED", $"Payment '{original.BusinessId.Value}' has already been voided.");
        }

        var voidEntry = Payment.CreateCompensatingVoid(
            original,
            voidBusinessId,
            command.AuditReason,
            actorContext.ActorId,
            timeProvider.GetUtcNow());

        // Append-only ledger: strictly INSERT compensating void entry (zero UPDATE on original row).
        await paymentRepository.AddAsync(voidEntry, ct);

        return new PaymentVoidedDto(
            voidEntry.Id,
            voidEntry.BusinessId.Value,
            original.Id,
            voidEntry.Amount.Amount,
            voidEntry.Amount.CurrencyCode,
            voidEntry.EntryStatus.ToString());
    }
}
