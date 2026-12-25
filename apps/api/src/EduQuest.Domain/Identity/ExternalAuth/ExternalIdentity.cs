using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.ExternalAuth;

public sealed class ExternalIdentity : AuditableEntity<Guid>
{
    public const string GoogleProvider = "Google";

    private ExternalIdentity(
        Guid id,
        Guid applicationUserId,
        string provider,
        GoogleSubjectId subjectId,
        string verifiedEmail,
        DateTimeOffset boundAtUtc)
        : base(id)
    {
        ApplicationUserId = applicationUserId;
        Provider = provider;
        SubjectId = subjectId;
        VerifiedEmail = verifiedEmail.Trim().ToLowerInvariant();
        BoundAtUtc = boundAtUtc;
        LastAuthenticatedAtUtc = boundAtUtc;
    }

    private ExternalIdentity()
    {
        Provider = GoogleProvider;
        SubjectId = default!;
        VerifiedEmail = string.Empty;
    }

    public Guid ApplicationUserId { get; private set; }
    public string Provider { get; private set; }
    public GoogleSubjectId SubjectId { get; private set; }
    public string VerifiedEmail { get; private set; }
    public DateTimeOffset BoundAtUtc { get; private set; }
    public DateTimeOffset? ReboundAtUtc { get; private set; }
    public DateTimeOffset LastAuthenticatedAtUtc { get; private set; }

    internal static ExternalIdentity CreateGoogleBinding(
        Guid applicationUserId,
        GoogleSubjectId subjectId,
        string verifiedEmail,
        DateTimeOffset utcNow) =>
        new(Guid.CreateVersion7(), applicationUserId, GoogleProvider, subjectId, verifiedEmail, utcNow);

    internal void RecordLogin(string verifiedEmail, DateTimeOffset utcNow)
    {
        VerifiedEmail = verifiedEmail.Trim().ToLowerInvariant();
        LastAuthenticatedAtUtc = utcNow;
    }

    internal void PrivilegedRebind(GoogleSubjectId newSubjectId, string verifiedEmail, DateTimeOffset utcNow)
    {
        SubjectId = newSubjectId;
        VerifiedEmail = verifiedEmail.Trim().ToLowerInvariant();
        ReboundAtUtc = utcNow;
        LastAuthenticatedAtUtc = utcNow;
    }
}
