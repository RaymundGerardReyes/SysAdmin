using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Accounts.Commands.UpdateExternalAccountStatus;

public sealed class UpdateExternalAccountStatusHandler(
    IServiceAccountRepository accountRepository,
    IAccessAssignmentRepository assignmentRepository)
    : IControlledCommandHandler<UpdateExternalAccountStatusCommand, ExternalAccountStatusUpdatedDto>
{
    public async Task<Result<ExternalAccountStatusUpdatedDto>> HandleAsync(
        UpdateExternalAccountStatusCommand command,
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

        var activeCount = await assignmentRepository.CountActiveByAccountAsync(account.Id, ct);
        var protection = SharedAccountProtectionPolicy.EvaluateStatusChange(
            account.IsSharedAccount,
            activeCount,
            command.NewStatus,
            command.AuditReason);

        if (!protection.IsAllowed)
        {
            return Error.BusinessRule(protection.DenialCode!, protection.DenialMessage!);
        }

        account.UpdateExternalStatus(command.NewStatus, activeCount, command.AuditReason);

        return new ExternalAccountStatusUpdatedDto(
            account.Id,
            account.ExternalStatus.ToString(),
            account.IsSharedAccount,
            account.RowVersion + 1);
    }
}
