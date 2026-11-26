using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Accounts.Commands.RecordProviderVerification;

public sealed class RecordProviderVerificationHandler(
    IServiceAccountRepository accountRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RecordProviderVerificationCommand, ProviderVerificationRecordedDto>
{
    public async Task<Result<ProviderVerificationRecordedDto>> HandleAsync(
        RecordProviderVerificationCommand command,
        CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(command.ServiceAccountId, ct);
        if (account is null)
        {
            return Error.NotFound("SERVICE_ACCOUNT_NOT_FOUND", "Service account was not found.");
        }

        if (account.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Service account modified by another actor. Reload and retry.");
        }

        var utcNow = timeProvider.GetUtcNow();
        account.RecordProviderVerification(
            command.VerificationStatus,
            actorContext.ActorId,
            command.VerificationNotes,
            utcNow);

        return new ProviderVerificationRecordedDto(
            account.Id,
            account.VerificationStatus.ToString(),
            account.ExternalStatus.ToString(),
            utcNow,
            account.RowVersion + 1);
    }
}
