using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Notifications.Deliveries;

/// <summary>
/// Isolated Google Chat transport identity mapping for an Employee.
/// Keeps Google Chat user/space state decoupled from core.employees.
/// </summary>
public sealed partial class EmployeeChatIdentity : EntityBase<Guid>
{
    [GeneratedRegex("^users/[0-9]{1,64}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex NumericGoogleChatUserRegex();

    [GeneratedRegex("^spaces/[A-Za-z0-9_-]{1,120}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex GoogleChatSpaceRegex();

    private EmployeeChatIdentity(
        Guid id,
        Guid employeeId,
        string googleChatUserResourceName,
        string? directMessageSpaceName,
        string resolutionSource,
        DateTimeOffset verifiedAtUtc,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        EmployeeId = employeeId;
        GoogleChatUserResourceName = googleChatUserResourceName;
        DirectMessageSpaceName = directMessageSpaceName;
        ResolutionSource = resolutionSource;
        VerifiedAtUtc = verifiedAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    private EmployeeChatIdentity()
    {
        GoogleChatUserResourceName = string.Empty;
        ResolutionSource = string.Empty;
    }

    public Guid EmployeeId { get; private set; }
    public string GoogleChatUserResourceName { get; private set; }
    public string? DirectMessageSpaceName { get; private set; }
    public string ResolutionSource { get; private set; }
    public DateTimeOffset VerifiedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public static bool IsValidUserResourceName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && NumericGoogleChatUserRegex().IsMatch(value.Trim());

    public static bool IsValidSpaceName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && GoogleChatSpaceRegex().IsMatch(value.Trim());

    public static EmployeeChatIdentity Create(
        Guid employeeId,
        string googleChatUserResourceName,
        string? directMessageSpaceName,
        string resolutionSource,
        DateTimeOffset utcNow)
    {
        if (employeeId == Guid.Empty)
            throw new DomainException("CHAT_IDENTITY_EMPLOYEE_REQUIRED", "EmployeeId is required.");

        var normalizedUser = ValidateUserResource(googleChatUserResourceName);
        var normalizedSpace = ValidateOptionalSpace(directMessageSpaceName);
        var normalizedSource = ValidateSource(resolutionSource);

        return new EmployeeChatIdentity(
            Guid.CreateVersion7(),
            employeeId,
            normalizedUser,
            normalizedSpace,
            normalizedSource,
            verifiedAtUtc: utcNow,
            createdAtUtc: utcNow);
    }

    public void UpdateMapping(
        string googleChatUserResourceName,
        string? directMessageSpaceName,
        string resolutionSource,
        DateTimeOffset utcNow)
    {
        GoogleChatUserResourceName = ValidateUserResource(googleChatUserResourceName);
        if (!string.IsNullOrWhiteSpace(directMessageSpaceName))
        {
            DirectMessageSpaceName = ValidateOptionalSpace(directMessageSpaceName);
        }
        ResolutionSource = ValidateSource(resolutionSource);
        VerifiedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void CacheDirectMessageSpace(string directMessageSpaceName, DateTimeOffset utcNow)
    {
        var normalized = ValidateOptionalSpace(directMessageSpaceName)
            ?? throw new DomainException("CHAT_SPACE_REQUIRED", "Direct message space name is required.");
        DirectMessageSpaceName = normalized;
        VerifiedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    private static string ValidateUserResource(string raw)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        if (!NumericGoogleChatUserRegex().IsMatch(trimmed))
        {
            throw new DomainException(
                "CHAT_USER_RESOURCE_INVALID",
                "Google Chat user resource must be canonical numeric format 'users/{numeric_id}' (never email or internal UUID).");
        }
        return trimmed;
    }

    private static string? ValidateOptionalSpace(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();
        if (!GoogleChatSpaceRegex().IsMatch(trimmed))
        {
            throw new DomainException(
                "CHAT_SPACE_NAME_INVALID",
                "Google Chat space resource name must match 'spaces/{space_id}'.");
        }
        return trimmed;
    }

    private static string ValidateSource(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("CHAT_RESOLUTION_SOURCE_REQUIRED", "Identity resolution source is required.");
        var trimmed = raw.Trim();
        return trimmed.Length <= 64 ? trimmed : trimmed[..64];
    }
}
