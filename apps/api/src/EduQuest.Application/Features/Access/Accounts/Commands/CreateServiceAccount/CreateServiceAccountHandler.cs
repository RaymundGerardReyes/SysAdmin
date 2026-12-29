using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Accounts.Commands.CreateServiceAccount;

public sealed class CreateServiceAccountHandler(
    IServiceRepository serviceRepository,
    IServiceAccountRepository accountRepository,
    IAccountPasswordVault passwordVault)
    : IControlledCommandHandler<CreateServiceAccountCommand, ServiceAccountCreatedDto>
{
    public async Task<Result<ServiceAccountCreatedDto>> HandleAsync(
        CreateServiceAccountCommand command,
        CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(command.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Target service was not found.");
        }

        service.EnsureActiveForProvisioning("CreateServiceAccount");

        var identifier = AccountIdentifier.Create(command.AccountIdentifier);
        if (await accountRepository.ExistsAsync(service.Id, identifier, ct))
        {
            return Error.Conflict(
                "SERVICE_ACCOUNT_ALREADY_EXISTS",
                $"Service account '{identifier.Value}' already exists under service '{service.BusinessId.Value}'.");
        }

        var account = ServiceAccount.Create(
            service.Id,
            identifier,
            command.DisplayLabel,
            command.IsSharedAccount);

        if (command.Password is not null)
        {
            account.UpdateDetails(
                account.DisplayLabel,
                await passwordVault.StoreAsync(account.Id, command.Password.Value, ct));
        }

        await accountRepository.AddAsync(account, ct);

        return new ServiceAccountCreatedDto(
            account.Id,
            account.ServiceId,
            account.AccountIdentifier.Value,
            account.DisplayLabel,
            account.IsSharedAccount,
            account.ExternalStatus.ToString(),
            account.VerificationStatus.ToString(),
            account.RowVersion,
            account.HasStoredPassword);
    }
}
