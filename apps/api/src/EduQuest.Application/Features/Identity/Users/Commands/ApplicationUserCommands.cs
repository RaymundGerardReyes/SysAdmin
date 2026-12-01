using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

// 1. CreateApplicationUser
public sealed record CreateApplicationUserCommand(
    string BusinessId,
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
        RuleFor(x => x.BusinessId).NotEmpty().MaximumLength(32).Matches(@"^USR-[A-Z0-9]{4,16}$");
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
        var businessId = UserBusinessId.Create(command.BusinessId);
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

// 2. UpdateApplicationUser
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

// 3. ReactivateApplicationUser
public sealed record ReactivateApplicationUserCommand(
    Guid UserId,
    long ExpectedRowVersion,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<ApplicationUserReactivatedDto>
{
    public string CommandName => "Identity.ReactivateApplicationUser";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed record ApplicationUserReactivatedDto(Guid Id, string Status, long RowVersion);

public sealed class ReactivateApplicationUserValidator : AbstractValidator<ReactivateApplicationUserCommand>
{
    public ReactivateApplicationUserValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ReactivateApplicationUserHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ReactivateApplicationUserCommand, ApplicationUserReactivatedDto>
{
    public async Task<Result<ApplicationUserReactivatedDto>> HandleAsync(
        ReactivateApplicationUserCommand command,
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

        if (user.EmploymentStanding == LinkedEmploymentStanding.Terminated)
        {
            return Error.BusinessRule(
                "USER_TERMINATED_CANNOT_REACTIVATE",
                "Cannot reactivate an application user whose linked employment standing is Terminated.");
        }

        var wasAlreadyActive = user.Status == ApplicationUserStatus.Active;
        user.Reactivate(command.AuditReason, actorContext.ActorId, timeProvider.GetUtcNow());

        return new ApplicationUserReactivatedDto(
            user.Id,
            user.Status.ToString(),
            wasAlreadyActive ? user.RowVersion : user.RowVersion + 1);
    }
}

// 4. SignOutCurrentSession (self-scoped, idempotent)
public sealed record SignOutCurrentSessionCommand(string IdempotencyKey)
    : IControlledCommand<SignOutSessionDto>
{
    public string CommandName => "Identity.SignOutCurrentSession";
    public string? TargetEntityType => "ApplicationSession";
}

public sealed record SignOutSessionDto(Guid SessionId, bool Revoked, DateTimeOffset ProcessedAtUtc);

public sealed class SignOutCurrentSessionValidator : AbstractValidator<SignOutCurrentSessionCommand>
{
    public SignOutCurrentSessionValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SignOutCurrentSessionHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<SignOutCurrentSessionCommand, SignOutSessionDto>
{
    public async Task<Result<SignOutSessionDto>> HandleAsync(
        SignOutCurrentSessionCommand command,
        CancellationToken ct)
    {
        if (!actorContext.SessionId.HasValue || actorContext.SessionId.Value == Guid.Empty)
        {
            return Error.Unauthorized(
                "AUTH_SESSION_MISSING",
                "No active application session is attached to the current request.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var sessionId = actorContext.SessionId.Value;

        var revoked = await userRepository.RevokeSessionDirectlyAsync(
            sessionId,
            "User self sign-out",
            actorContext.ActorId,
            utcNow,
            ct);

        return new SignOutSessionDto(sessionId, revoked, utcNow);
    }
}
