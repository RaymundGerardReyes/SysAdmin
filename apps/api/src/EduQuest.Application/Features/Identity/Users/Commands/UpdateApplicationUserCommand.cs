using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record UpdateApplicationUserCommand(
    Guid UserId,
    string DisplayName,
    Guid? LinkedEmployeeId,
    string? CredentialVaultUri,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<ApplicationUserUpdatedDto>
{
    public string CommandName => "Identity.UpdateApplicationUser";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed record ApplicationUserUpdatedDto(
    Guid Id,
    string DisplayName,
    Guid? LinkedEmployeeId,
    string EmploymentStanding,
    long RowVersion);

public sealed class UpdateApplicationUserValidator : AbstractValidator<UpdateApplicationUserCommand>
{
    public UpdateApplicationUserValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CredentialVaultUri)
            .MaximumLength(500)
            .Matches(@"^(dotenvx|vault|env)://[A-Z0-9_\-/.]{3,128}$")
            .When(x => !string.IsNullOrWhiteSpace(x.CredentialVaultUri))
            .WithMessage("Credential vault reference must use dotenvx://, vault://, or env://.");
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateApplicationUserHandler(
    IApplicationUserRepository userRepository,
    IEmployeeRepository employeeRepository)
    : IControlledCommandHandler<UpdateApplicationUserCommand, ApplicationUserUpdatedDto>
{
    public async Task<Result<ApplicationUserUpdatedDto>> HandleAsync(
        UpdateApplicationUserCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Application user was not found.");
        }

        if (user.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Application user was modified by another actor. Reload and retry.");
        }

        var resolvedStanding = LinkedEmploymentStanding.NotLinked;
        if (command.LinkedEmployeeId.HasValue)
        {
            var employee = await employeeRepository.GetByIdAsync(command.LinkedEmployeeId.Value, ct);
            if (employee is null)
            {
                return Error.NotFound("EMPLOYEE_NOT_FOUND", "Specified linked employee does not exist.");
            }

            if (await userRepository.ExistsByLinkedEmployeeIdAsync(employee.Id, excludeUserId: user.Id, ct))
            {
                return Error.Conflict("EMPLOYEE_ALREADY_LINKED", "This employee is already linked to another application user.");
            }

            resolvedStanding = employee.IsCurrentlyEmployed
                ? LinkedEmploymentStanding.Active
                : LinkedEmploymentStanding.Terminated;
        }

        CredentialVaultReference? vaultRef = string.IsNullOrWhiteSpace(command.CredentialVaultUri)
            ? null
            : CredentialVaultReference.Create(command.CredentialVaultUri);

        user.UpdateProfile(command.DisplayName, command.LinkedEmployeeId, resolvedStanding, vaultRef);

        return new ApplicationUserUpdatedDto(
            user.Id,
            user.DisplayName,
            user.LinkedEmployeeId,
            user.EmploymentStanding.ToString(),
            user.RowVersion + 1);
    }
}
