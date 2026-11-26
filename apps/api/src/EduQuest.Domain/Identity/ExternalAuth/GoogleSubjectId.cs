using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.ExternalAuth;

public sealed record GoogleSubjectId
{
    public string Value { get; }

    private GoogleSubjectId(string value) => Value = value;

    public static GoogleSubjectId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("GOOGLE_SUB_REQUIRED", "Google OIDC subject ('sub') claim is required.");
        }

        var trimmed = raw.Trim();
        if (trimmed.Length is < 6 or > 255)
        {
            throw new DomainException("GOOGLE_SUB_INVALID", "Google OIDC subject ('sub') claim length is invalid.");
        }

        return new GoogleSubjectId(trimmed);
    }

    public override string ToString() => Value;
}
