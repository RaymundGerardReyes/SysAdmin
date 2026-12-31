namespace EduQuest.Infrastructure.ZohoExpense;

public enum ZohoOutcome
{
    Ok,
    /// <summary>Zoho said no. Repeating the same call will not help.</summary>
    Rejected,
    SignInNeeded,
    RateLimited,
    /// <summary>The connection was never made, so Zoho cannot have acted.</summary>
    NotSent,
    /// <summary>Zoho may have acted. Look it up before doing anything else.</summary>
    Unknown
}

public sealed record ZohoResult<T>(ZohoOutcome Outcome, T? Value, string? Message = null, TimeSpan? RetryAfter = null)
    where T : class;

public sealed record ZohoPurchaseRequest(string Id, string? Number, string? Status);

public sealed record ZohoNewPurchaseRequest(
    string Reference,
    DateOnly ExpectedDate,
    string ItemName,
    decimal Price,
    string CategoryId,
    string CurrencyId,
    string BusinessPurpose,
    string Notes,
    string PdfFileName,
    byte[] Pdf);

/// <summary>Only the three calls EduQuest needs. Approving is deliberately absent.</summary>
public interface IZohoExpenseClient
{
    /// <summary>A null value with Ok means Zoho has no request with exactly this reference.</summary>
    Task<ZohoResult<ZohoPurchaseRequest>> FindByReferenceAsync(string reference, CancellationToken ct);
    Task<ZohoResult<ZohoPurchaseRequest>> CreateAsync(ZohoNewPurchaseRequest request, CancellationToken ct);
    Task<ZohoResult<ZohoPurchaseRequest>> SubmitAsync(string zohoRequestId, CancellationToken ct);
}
