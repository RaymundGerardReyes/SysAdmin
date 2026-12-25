using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.ChatIdentities;

public sealed record GetEmployeeChatIdentityQuery(Guid EmployeeId)
    : IQuery<EmployeeChatIdentityDto>
{
    public string QueryName => "Notifications.GetEmployeeChatIdentity";
    public string? TargetEntityType => nameof(EmployeeChatIdentity);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed class GetEmployeeChatIdentityHandler(IEmployeeChatIdentityRepository repository)
    : IQueryHandler<GetEmployeeChatIdentityQuery, EmployeeChatIdentityDto>
{
    public async Task<Result<EmployeeChatIdentityDto>> HandleAsync(
        GetEmployeeChatIdentityQuery query,
        CancellationToken ct)
    {
        var identity = await repository.GetByEmployeeIdAsync(query.EmployeeId, ct);
        if (identity is null)
        {
            return Error.NotFound("CHAT_IDENTITY_NOT_FOUND", "No Google Chat identity mapping exists for this employee.");
        }

        return new EmployeeChatIdentityDto(
            identity.Id,
            identity.EmployeeId,
            identity.GoogleChatUserResourceName,
            identity.DirectMessageSpaceName,
            identity.ResolutionSource,
            identity.VerifiedAtUtc,
            identity.CreatedAtUtc,
            identity.UpdatedAtUtc);
    }
}

public sealed record UpsertEmployeeChatIdentityCommand(
    Guid EmployeeId,
    string GoogleChatUserResourceName,
    string? DirectMessageSpaceName,
    string ResolutionSource,
    string IdempotencyKey)
    : IControlledCommand<EmployeeChatIdentityDto>
{
    public string CommandName => "Notifications.UpsertEmployeeChatIdentity";
    public string? TargetEntityType => nameof(EmployeeChatIdentity);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed class UpsertEmployeeChatIdentityValidator : AbstractValidator<UpsertEmployeeChatIdentityCommand>
{
    public UpsertEmployeeChatIdentityValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.GoogleChatUserResourceName)
            .NotEmpty()
            .Matches("^users/[0-9]{1,64}$")
            .WithMessage("Google Chat user resource must be canonical numeric format 'users/{numeric_id}'.");
        RuleFor(x => x.DirectMessageSpaceName)
            .Matches("^spaces/[A-Za-z0-9_-]{1,120}$")
            .When(x => !string.IsNullOrWhiteSpace(x.DirectMessageSpaceName))
            .WithMessage("Direct message space name must match 'spaces/{space_id}'.");
        RuleFor(x => x.ResolutionSource).NotEmpty().MaximumLength(64);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpsertEmployeeChatIdentityHandler(
    IEmployeeRepository employeeRepository,
    IEmployeeChatIdentityRepository chatIdentityRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<UpsertEmployeeChatIdentityCommand, EmployeeChatIdentityDto>
{
    public async Task<Result<EmployeeChatIdentityDto>> HandleAsync(
        UpsertEmployeeChatIdentityCommand command,
        CancellationToken ct)
    {
        var employee = await employeeRepository.GetByIdAsync(command.EmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Target employee was not found.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var existing = await chatIdentityRepository.GetByEmployeeIdAsync(command.EmployeeId, ct);
        if (existing is null)
        {
            existing = EmployeeChatIdentity.Create(
                command.EmployeeId,
                command.GoogleChatUserResourceName,
                command.DirectMessageSpaceName,
                command.ResolutionSource,
                utcNow);
            await chatIdentityRepository.AddAsync(existing, ct);
        }
        else
        {
            existing.UpdateMapping(
                command.GoogleChatUserResourceName,
                command.DirectMessageSpaceName,
                command.ResolutionSource,
                utcNow);
        }

        return new EmployeeChatIdentityDto(
            existing.Id,
            existing.EmployeeId,
            existing.GoogleChatUserResourceName,
            existing.DirectMessageSpaceName,
            existing.ResolutionSource,
            existing.VerifiedAtUtc,
            existing.CreatedAtUtc,
            existing.UpdatedAtUtc);
    }
}

public sealed record RecordGoogleChatOnboardingEventCommand(
    string EmployeeWorkEmail,
    string GoogleChatUserResourceName,
    string DirectMessageSpaceName,
    string IdempotencyKey)
    : IControlledCommand<EmployeeChatIdentityDto>
{
    public string CommandName => "Notifications.UpsertEmployeeChatIdentity";
    public string? TargetEntityType => nameof(EmployeeChatIdentity);
    public string? TargetEntityId => EmployeeWorkEmail;
}

public sealed class RecordGoogleChatOnboardingEventValidator : AbstractValidator<RecordGoogleChatOnboardingEventCommand>
{
    public RecordGoogleChatOnboardingEventValidator()
    {
        RuleFor(x => x.EmployeeWorkEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.GoogleChatUserResourceName).NotEmpty().Matches("^users/[0-9]{1,64}$");
        RuleFor(x => x.DirectMessageSpaceName).NotEmpty().Matches("^spaces/[A-Za-z0-9_-]{1,120}$");
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RecordGoogleChatOnboardingEventHandler(
    IEmployeeChatIdentityRepository chatIdentityRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RecordGoogleChatOnboardingEventCommand, EmployeeChatIdentityDto>
{
    public async Task<Result<EmployeeChatIdentityDto>> HandleAsync(
        RecordGoogleChatOnboardingEventCommand command,
        CancellationToken ct)
    {
        var employeeId = await chatIdentityRepository.FindEmployeeIdByWorkEmailAsync(command.EmployeeWorkEmail, ct);
        if (!employeeId.HasValue)
        {
            return Error.NotFound(
                "EMPLOYEE_EMAIL_NOT_FOUND",
                "No employee record matches the supplied corporate email address.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var existing = await chatIdentityRepository.GetByEmployeeIdAsync(employeeId.Value, ct);
        if (existing is null)
        {
            existing = EmployeeChatIdentity.Create(
                employeeId.Value,
                command.GoogleChatUserResourceName,
                command.DirectMessageSpaceName,
                resolutionSource: "ChatAddedToSpace",
                utcNow);
            await chatIdentityRepository.AddAsync(existing, ct);
        }
        else
        {
            existing.UpdateMapping(
                command.GoogleChatUserResourceName,
                command.DirectMessageSpaceName,
                resolutionSource: "ChatAddedToSpace",
                utcNow);
        }

        return new EmployeeChatIdentityDto(
            existing.Id,
            existing.EmployeeId,
            existing.GoogleChatUserResourceName,
            existing.DirectMessageSpaceName,
            existing.ResolutionSource,
            existing.VerifiedAtUtc,
            existing.CreatedAtUtc,
            existing.UpdatedAtUtc);
    }
}
