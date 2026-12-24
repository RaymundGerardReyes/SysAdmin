using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record CreateApplicationUserCommand(
    string? BusinessId,
    string Email,
    string DisplayName,
    Guid? LinkedEmployeeId,
    string? CredentialVaultUri,
    string IdempotencyKey)
    : IControlledCommand<ApplicationUserCreatedDto>
{
    public string CommandName => "Identity.CreateApplicationUser";
    public string? TargetEntityType => nameof(ApplicationUser);
}

public sealed record ApplicationUserCreatedDto(
    Guid Id,
    string BusinessId,
    string Email,
    string DisplayName,
    string Status,
    long RowVersion);

public sealed class CreateApplicationUserValidator : AbstractValidator<CreateApplicationUserCommand>
{
    public CreateApplicationUserValidator()
    {
        RuleFor(x => x.BusinessId)
            .MaximumLength(32)
            .Matches(@"^USR-[A-Z0-9]{4,16}$")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessId));
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CredentialVaultUri)
            .MaximumLength(500)
            .Matches(@"^(dotenvx|vault|env)://[A-Z0-9_\-/.]{3,128}$")
            .When(x => !string.IsNullOrWhiteSpace(x.CredentialVaultUri))
            .WithMessage("Credential vault reference must use dotenvx://, vault://, or env://.");
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateApplicationUserHandler(
    IApplicationUserRepository userRepository,
    IEmployeeRepository employeeRepository)
    : IControlledCommandHandler<CreateApplicationUserCommand, ApplicationUserCreatedDto>
{
    public async Task<Result<ApplicationUserCreatedDto>> HandleAsync(
        CreateApplicationUserCommand command,
        CancellationToken ct)
    {
        var businessId = string.IsNullOrWhiteSpace(command.BusinessId)
            ? await userRepository.NextBusinessIdAsync(ct)
            : UserBusinessId.Create(command.BusinessId);
        if (await userRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("USER_BUSINESS_ID_EXISTS", $"Application user '{businessId.Value}' already exists.");
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByNormalizedEmailAsync(normalizedEmail, excludeUserId: null, ct))
        {
            return Error.Conflict("USER_EMAIL_EXISTS", $"An application user with email '{normalizedEmail}' already exists.");
        }

        LinkedEmploymentStanding? resolvedStanding = null;
        if (command.LinkedEmployeeId.HasValue)
        {
            var employee = await employeeRepository.GetByIdAsync(command.LinkedEmployeeId.Value, ct);
            if (employee is null)
            {
                return Error.NotFound("EMPLOYEE_NOT_FOUND", "Specified linked employee does not exist.");
            }

            if (await userRepository.ExistsByLinkedEmployeeIdAsync(employee.Id, excludeUserId: null, ct))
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

        var user = ApplicationUser.Create(
            businessId,
            normalizedEmail,
            command.DisplayName,
            command.LinkedEmployeeId,
            vaultRef);

        if (resolvedStanding.HasValue && user.EmploymentStanding != resolvedStanding.Value)
        {
            user.UpdateEmploymentStanding(resolvedStanding.Value);
        }

        await userRepository.AddAsync(user, ct);
        return new ApplicationUserCreatedDto(
            user.Id,
            user.BusinessId.Value,
            user.NormalizedEmail,
            user.DisplayName,
            user.Status.ToString(),
            user.RowVersion);
    }
}
