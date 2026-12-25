namespace EduQuest.Application.Abstractions.Security;

public sealed record GoogleOidcClaims(
    bool IsValid,
    string? Subject = null,
    string? Email = null,
    bool EmailVerified = false,
    string? DisplayName = null,
    string? FailureCode = null,
    string? FailureReason = null)
{
    public static GoogleOidcClaims Invalid(string code, string reason) =>
        new(false, FailureCode: code, FailureReason: reason);
}

public interface IGoogleOidcTokenValidator
{
    Task<GoogleOidcClaims> ValidateIdTokenAsync(string idToken, CancellationToken ct);
}
