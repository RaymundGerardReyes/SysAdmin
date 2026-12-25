namespace EduQuest.Application.Abstractions.Security;

public sealed record CloudflareJwtValidationResult(
    bool IsValid,
    string? Subject = null,
    string? Email = null,
    Guid? SessionId = null,
    IReadOnlyCollection<string>? Roles = null,
    IReadOnlyCollection<string>? Permissions = null,
    string? FailureCode = null,
    string? FailureReason = null)
{
    public static CloudflareJwtValidationResult Invalid(string code, string reason) =>
        new(false, FailureCode: code, FailureReason: reason);
}

public interface ICloudflareAccessJwtValidator
{
    Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct);
}
