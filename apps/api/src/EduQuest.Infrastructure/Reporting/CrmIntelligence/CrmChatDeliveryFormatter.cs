using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.GoogleChat;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal static class CrmChatDeliveryFormatter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string BuildChatMessage(
        CrmReportDelivery delivery,
        string portalBaseUrl,
        bool includeVaultLink)
    {
        var sb = new StringBuilder(512);
        sb.AppendLine($"*EduQuest CRM Intelligence — {delivery.Title}*");
        sb.AppendLine($"• Report: {delivery.ReportKind} (`{delivery.DeliveryBusinessId}`)");
        sb.AppendLine($"• Window: {delivery.WindowLabel}");
        if (!string.IsNullOrWhiteSpace(delivery.PurposeSummary))
            sb.AppendLine($"• Purpose: {delivery.PurposeSummary}");

        var included = DeserializeList(delivery.IncludedActorsJson);
        if (included.Count > 0)
            sb.AppendLine($"• Included Staff ({included.Count}): {string.Join(", ", included.Take(10))}{(included.Count > 10 ? $" +{included.Count - 10} more" : string.Empty)}");

        if (!string.IsNullOrWhiteSpace(delivery.CoverMessage))
        {
            sb.AppendLine();
            sb.AppendLine(delivery.CoverMessage.Trim());
        }

        if (includeVaultLink)
        {
            var url = $"{portalBaseUrl.TrimEnd('/')}/reporting/crm-intelligence/shared/{delivery.Id}";
            sb.AppendLine();
            sb.AppendLine($"Open & Download (Email-Authorized Access): {url}");
            var viewers = delivery.ViewerGrants.Select(g => g.NormalizedEmail).OrderBy(e => e).ToArray();
            if (viewers.Length > 0)
            {
                sb.AppendLine($"Authorized viewer emails ({viewers.Length}): {string.Join(", ", viewers.Take(8))}{(viewers.Length > 8 ? $" +{viewers.Length - 8} more" : string.Empty)}");
            }
            sb.AppendLine($"Link expires: {delivery.ExpiresAtUtc:dd MMM yyyy HH:mm} UTC");
        }

        return sb.ToString().Trim();
    }

    public static IReadOnlyList<(string FileName, string ContentType, byte[] Bytes)> ExtractAllArtifacts(CrmReportDelivery delivery)
    {
        var files = new List<(string, string, byte[])>();
        if (delivery.PrimaryFileBytes is { Length: > 0 })
            files.Add((delivery.PrimaryFileName, delivery.PrimaryContentType, delivery.PrimaryFileBytes));

        if (!string.IsNullOrWhiteSpace(delivery.AdditionalArtifactsJson))
        {
            var extras = JsonSerializer.Deserialize<List<CrmStoredArtifactEntry>>(delivery.AdditionalArtifactsJson, JsonOptions);
            if (extras is not null)
            {
                foreach (var ex in extras)
                {
                    if (!string.IsNullOrWhiteSpace(ex.ContentBase64))
                        files.Add((ex.FileName, ex.ContentType, Convert.FromBase64String(ex.ContentBase64)));
                }
            }
        }
        return files;
    }

    public static string ResolvePortalBaseUrl(IOptions<GoogleChatOptions> chatOptions, IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(chatOptions.Value.PortalBaseUrl))
            return chatOptions.Value.PortalBaseUrl.Trim().TrimEnd('/');
        var appUrl = configuration["NEXT_PUBLIC_APP_URL"];
        if (!string.IsNullOrWhiteSpace(appUrl)) return appUrl.Trim().TrimEnd('/');
        var corsFirst = configuration["Cors:AllowedOrigins:0"]
            ?? configuration["CORS_ALLOWED_ORIGINS"]?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        return !string.IsNullOrWhiteSpace(corsFirst) ? corsFirst.Trim().TrimEnd('/') : "http://localhost:3000";
    }

    private static IReadOnlyList<string> DeserializeList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? []; }
        catch { return []; }
    }
}
