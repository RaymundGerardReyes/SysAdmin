using System.Security.Cryptography;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.Events;

namespace EduQuest.Domain.Reporting.CrmDistribution;

public sealed class CrmReportDelivery : AggregateRoot<Guid>
{
    private readonly List<CrmReportViewerGrant> _viewerGrants = [];

    private CrmReportDelivery()
    {
        DeliveryBusinessId = string.Empty;
        SenderDisplayName = string.Empty;
        SenderEmail = string.Empty;
        Title = string.Empty;
        PurposeSummary = string.Empty;
        WindowLabel = string.Empty;
        IncludedActorsJson = "[]";
        ReportSummaryJson = "{}";
        PrimaryFileName = string.Empty;
        PrimaryContentType = string.Empty;
        PrimaryFileSha256 = string.Empty;
    }

    public string DeliveryBusinessId { get; private set; }
    public Guid? ScheduleId { get; private set; }
    public Guid OwnerApplicationUserId { get; private set; }
    public string SenderDisplayName { get; private set; }
    public string SenderEmail { get; private set; }
    public CrmReportKind ReportKind { get; private set; }
    public string Title { get; private set; }
    public string PurposeSummary { get; private set; }
    public string WindowLabel { get; private set; }
    public string IncludedActorsJson { get; private set; }
    public CrmDeliveryVisibilityMode VisibilityMode { get; private set; }
    public string? TargetSpaceName { get; private set; }
    public string? CoverMessage { get; private set; }
    public bool SelfScopePerRecipientDm { get; private set; }
    public string? GoogleChatMessageName { get; private set; }
    public CrmDeliveryStatus DeliveryStatus { get; private set; }
    public string? FailureDetail { get; private set; }
    public string ReportSummaryJson { get; private set; }
    public string PrimaryFileName { get; private set; }
    public string PrimaryContentType { get; private set; }
    public byte[]? PrimaryFileBytes { get; private set; }
    public string PrimaryFileSha256 { get; private set; }
    public string? AdditionalArtifactsJson { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? PayloadPrunedAtUtc { get; private set; }

    public IReadOnlyCollection<CrmReportViewerGrant> ViewerGrants => _viewerGrants.AsReadOnly();

    public static string FormatBusinessId(long sequenceValue) => $"CRMDEL-{sequenceValue:D5}";

    public static CrmReportDelivery CreatePending(
        string businessId,
        Guid? scheduleId,
        Guid ownerApplicationUserId,
        string senderDisplayName,
        string senderEmail,
        CrmReportKind reportKind,
        string title,
        string purposeSummary,
        string windowLabel,
        string includedActorsJson,
        CrmDeliveryVisibilityMode visibilityMode,
        string? targetSpaceName,
        string? coverMessage,
        bool selfScopePerRecipientDm,
        string reportSummaryJson,
        string primaryFileName,
        string primaryContentType,
        byte[] primaryFileBytes,
        string? additionalArtifactsJson,
        IEnumerable<string> authorizedViewerEmails,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset utcNow,
        bool enqueueOutboxDispatch = true)
    {
        var delivery = new CrmReportDelivery
        {
            Id = Guid.CreateVersion7(),
            DeliveryBusinessId = businessId.Trim(),
            ScheduleId = scheduleId,
            OwnerApplicationUserId = ownerApplicationUserId,
            SenderDisplayName = senderDisplayName.Trim(),
            SenderEmail = senderEmail.Trim().ToLowerInvariant(),
            ReportKind = reportKind,
            Title = title.Trim(),
            PurposeSummary = (purposeSummary ?? string.Empty).Trim(),
            WindowLabel = windowLabel.Trim(),
            IncludedActorsJson = string.IsNullOrWhiteSpace(includedActorsJson) ? "[]" : includedActorsJson,
            VisibilityMode = visibilityMode,
            TargetSpaceName = targetSpaceName?.Trim(),
            CoverMessage = coverMessage?.Trim(),
            SelfScopePerRecipientDm = selfScopePerRecipientDm,
            DeliveryStatus = CrmDeliveryStatus.Pending,
            ReportSummaryJson = string.IsNullOrWhiteSpace(reportSummaryJson) ? "{}" : reportSummaryJson,
            PrimaryFileName = primaryFileName.Trim(),
            PrimaryContentType = primaryContentType.Trim(),
            PrimaryFileBytes = primaryFileBytes,
            PrimaryFileSha256 = Convert.ToHexString(SHA256.HashData(primaryFileBytes)).ToLowerInvariant(),
            AdditionalArtifactsJson = additionalArtifactsJson,
            ExpiresAtUtc = expiresAtUtc
        };

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawEmail in authorizedViewerEmails)
        {
            var normalized = (rawEmail ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.Length > 0 && seen.Add(normalized))
            {
                delivery._viewerGrants.Add(CrmReportViewerGrant.Create(delivery.Id, normalized));
            }
        }

        if (enqueueOutboxDispatch)
        {
            delivery.RaiseDomainEvent(new CrmReportDispatchRequestedDomainEvent(
                Guid.CreateVersion7(),
                delivery.Id,
                scheduleId,
                ownerApplicationUserId,
                utcNow));
        }

        return delivery;
    }

    public void MarkDelivered(string? chatMessageName, CrmDeliveryStatus status = CrmDeliveryStatus.Delivered, string? detail = null)
    {
        GoogleChatMessageName = chatMessageName?.Trim();
        DeliveryStatus = status;
        FailureDetail = detail?.Trim();
    }

    public void MarkFailed(string detail)
    {
        DeliveryStatus = CrmDeliveryStatus.Failed;
        FailureDetail = detail.Length > 500 ? detail[..500] : detail;
    }

    public bool IsViewerAuthorized(string normalizedEmail, bool isSuperAdmin) =>
        isSuperAdmin ||
        string.Equals(SenderEmail, normalizedEmail, StringComparison.OrdinalIgnoreCase) ||
        _viewerGrants.Any(g => string.Equals(g.NormalizedEmail, normalizedEmail, StringComparison.OrdinalIgnoreCase));
}

public sealed class CrmReportViewerGrant
{
    private CrmReportViewerGrant()
    {
        NormalizedEmail = string.Empty;
        DeliveryStatus = "Pending";
    }

    public Guid Id { get; private set; }
    public Guid DeliveryId { get; private set; }
    public string NormalizedEmail { get; private set; }
    public string? DmSpaceName { get; private set; }
    public string? DmMessageName { get; private set; }
    public string DeliveryStatus { get; private set; }
    public DateTimeOffset? FirstViewedAtUtc { get; private set; }
    public DateTimeOffset? LastDownloadedAtUtc { get; private set; }
    public int DownloadCount { get; private set; }

    public static CrmReportViewerGrant Create(Guid deliveryId, string normalizedEmail) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            DeliveryId = deliveryId,
            NormalizedEmail = normalizedEmail.Trim().ToLowerInvariant(),
            DeliveryStatus = "Pending"
        };

    public void RecordDmOutcome(string? spaceName, string? messageName, string status)
    {
        DmSpaceName = spaceName?.Trim();
        DmMessageName = messageName?.Trim();
        DeliveryStatus = status.Trim();
    }

    public void RecordView(DateTimeOffset utcNow)
    {
        FirstViewedAtUtc ??= utcNow;
    }

    public void RecordDownload(DateTimeOffset utcNow)
    {
        FirstViewedAtUtc ??= utcNow;
        LastDownloadedAtUtc = utcNow;
        DownloadCount++;
    }
}
