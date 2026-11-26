using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Accounts;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Accounts.Commands.RecordProviderVerification;

public sealed record RecordProviderVerificationCommand(
    Guid ServiceAccountId,
    ProviderVerificationStatus VerificationStatus,
    string? VerificationNotes,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<ProviderVerificationRecordedDto>
{
    public string CommandName => "Access.RecordProviderVerification";
    public string? TargetEntityType => nameof(ServiceAccount);
    public string? TargetEntityId => ServiceAccountId.ToString();
}

public sealed record ProviderVerificationRecordedDto(
    Guid ServiceAccountId,
    string VerificationStatus,
    string ExternalStatus,
    DateTimeOffset VerifiedAtUtc,
    long RowVersion);

public sealed class RecordProviderVerificationValidator : AbstractValidator<RecordProviderVerificationCommand>
{
    public RecordProviderVerificationValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
        RuleFor(x => x.VerificationNotes).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
