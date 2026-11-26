using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.ExternalAuth;

/// <summary>
/// Prevents silent account takeover by blocking any standard login attempt that presents a
/// different Google 'sub' than the one permanently bound to the ApplicationUser.
/// </summary>
public sealed class ImmutableGoogleSubjectBindingRule(
    GoogleSubjectId? existingSubject,
    GoogleSubjectId incomingSubject)
    : IBusinessRule
{
    public string Code => "GOOGLE_SUBJECT_IMMUTABLE_CONFLICT";

    public string Message =>
        "This account is already bound to a different Google identity. Privileged administrative rebinding is required.";

    public bool IsBroken() =>
        existingSubject is not null &&
        !string.Equals(existingSubject.Value, incomingSubject.Value, StringComparison.Ordinal);
}
