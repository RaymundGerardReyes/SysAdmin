using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.ZohoBigin;

public sealed record RecordZohoBiginPreflightCommand(
    ZohoBiginPreflightReportDto Report,
    string IdempotencyKey)
    : IControlledCommand<ZohoBiginPreflightReportDto>
{
    public string CommandName => "Integrations.ManageZohoBigin";
    public string? TargetEntityType => nameof(ZohoBiginConnection);
    public string? TargetEntityId => ZohoBiginConnection.SingletonKey;
}

public sealed class RecordZohoBiginPreflightCommandValidator : AbstractValidator<RecordZohoBiginPreflightCommand>
{
    public RecordZohoBiginPreflightCommandValidator()
    {
        RuleFor(x => x.Report).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RecordZohoBiginPreflightCommandHandler(
    IZohoBiginConnectionRepository repository)
    : IControlledCommandHandler<RecordZohoBiginPreflightCommand, ZohoBiginPreflightReportDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<ZohoBiginPreflightReportDto>> HandleAsync(
        RecordZohoBiginPreflightCommand cmd,
        CancellationToken ct)
    {
        var conn = await repository.GetSingletonAsync(ct);
        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
        {
            return Error.NotFound("ZBIGIN_NOT_CONNECTED", "Zoho Bigin API Gateway is not connected.");
        }

        var pf = cmd.Report;
        conn.RecordPreflight(
            pf.OrgId,
            pf.OrgName,
            pf.OrgTimeZone,
            pf.LicenseEdition,
            pf.ConnectedZohoUserId,
            pf.ConnectedZohoEmail,
            pf.ConnectedProfileName,
            pf.IsAdminProfile,
            pf.SupportsIfModifiedSince,
            pf.DiscoveredSchemaJson,
            JsonSerializer.Serialize(pf, JsonOptions),
            pf.VerifiedAtUtc);

        return pf;
    }
}
