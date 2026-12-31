using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoExpense;

public sealed class ZohoExpenseClient(
    IHttpClientFactory httpClientFactory,
    IZohoAccessTokenProvider tokenProvider,
    IOptions<ZohoExpenseOptions> options,
    ILogger<ZohoExpenseClient> logger)
    : IZohoExpenseClient
{
    public const string HttpClientName = "ZohoExpense";

    public Task<ZohoResult<ZohoPurchaseRequest>> FindByReferenceAsync(string reference, CancellationToken ct) =>
        SendAsync(HttpMethod.Get, "purchaserequests", $"&reference_number={Uri.EscapeDataString(reference)}", null,
            json => json.TryGetProperty("purchase_requests", out var list) && list.ValueKind == JsonValueKind.Array
                ? (true, list.EnumerateArray().Where(x => Text(x, "reference_number") == reference).Select(Read).FirstOrDefault())
                : (false, null),
            ct);

    public Task<ZohoResult<ZohoPurchaseRequest>> CreateAsync(ZohoNewPurchaseRequest request, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(new
        {
            expected_date = request.ExpectedDate.ToString("yyyy-MM-dd"),
            reference_number = request.Reference,
            business_purpose = request.BusinessPurpose,
            notes = request.Notes,
            line_items = new[]
            {
                new
                {
                    name = request.ItemName,
                    quantity = 1,
                    price = request.Price,
                    account_id = request.CategoryId,
                    currency_id = request.CurrencyId
                }
            }
        });
        var pdf = new ByteArrayContent(request.Pdf);
        pdf.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var form = new MultipartFormDataContent
        {
            { new StringContent(body), "JSONString" },
            { pdf, "attachment[]", request.PdfFileName }
        };
        return SendAsync(HttpMethod.Post, "purchaserequests", string.Empty, form, ReadSingle, ct);
    }

    public Task<ZohoResult<ZohoPurchaseRequest>> SubmitAsync(string zohoRequestId, CancellationToken ct) =>
        SendAsync(HttpMethod.Post, $"purchaserequests/{Uri.EscapeDataString(zohoRequestId)}/submit", string.Empty,
            JsonContent.Create(new { }), _ => (true, new ZohoPurchaseRequest(zohoRequestId, null, "submitted")), ct);

    private async Task<ZohoResult<ZohoPurchaseRequest>> SendAsync(
        HttpMethod method, string path, string query, HttpContent? content,
        Func<JsonElement, (bool Understood, ZohoPurchaseRequest? Value)> read, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(
            method, $"{path}?organization_id={Uri.EscapeDataString(options.Value.OrganizationId)}{query}") { Content = content };
        message.Headers.TryAddWithoutValidation(
            "Authorization", $"Zoho-oauthtoken {await tokenProvider.GetAccessTokenAsync(ct)}");

        try
        {
            using var response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(message, ct);
            var json = Parse(await response.Content.ReadAsStringAsync(ct));
            var result = Interpret(response, json, read);
            if (result.Outcome != ZohoOutcome.Ok)
                logger.LogWarning("Zoho {Method} answered {StatusCode}: {Outcome}.", method.Method, (int)response.StatusCode, result.Outcome);
            return result;
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError is HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError)
        {
            logger.LogWarning("Zoho could not be reached.");
            return new(ZohoOutcome.NotSent, null, "Zoho could not be reached.");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Zoho did not answer: {Error}.", ex.GetType().Name);
            return new(ZohoOutcome.Unknown, null, "Zoho did not answer in time.");
        }
    }

    private static ZohoResult<ZohoPurchaseRequest> Interpret(
        HttpResponseMessage response, JsonElement? json, Func<JsonElement, (bool, ZohoPurchaseRequest?)> read)
    {
        if (response.IsSuccessStatusCode)
        {
            var (understood, value) = json is { ValueKind: JsonValueKind.Object } body ? read(body) : (false, null);
            return understood
                ? new(ZohoOutcome.Ok, value)
                : new(ZohoOutcome.Unknown, null, "Zoho gave an answer EduQuest could not read.");
        }

        var said = json is { ValueKind: JsonValueKind.Object } error ? Text(error, "message") : null;
        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new(ZohoOutcome.SignInNeeded, null, "Zoho needs to be connected again."),
            HttpStatusCode.TooManyRequests => new(ZohoOutcome.RateLimited, null, "Zoho is busy.", RetryAfter(response)),
            HttpStatusCode.RequestTimeout => new(ZohoOutcome.Unknown, null, "Zoho did not answer in time."),
            >= HttpStatusCode.InternalServerError => new(ZohoOutcome.Unknown, null, "Zoho had a problem."),
            _ => new(ZohoOutcome.Rejected, null, $"Zoho refused it: {said ?? "no reason given"}")
        };
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter is { } header
            ? header.Delta ?? (header.Date is { } date ? date - DateTimeOffset.UtcNow : null)
            : null;

    private static (bool, ZohoPurchaseRequest?) ReadSingle(JsonElement json) =>
        json.TryGetProperty("purchase_request", out var item) && Read(item) is { } value ? (true, value) : (false, null);

    private static ZohoPurchaseRequest? Read(JsonElement item) =>
        Text(item, "purchase_request_id") is { Length: > 0 } id
            ? new(id, Text(item, "purchase_request_number"), Text(item, "status"))
            : null;

    private static string? Text(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
            : null;

    private static JsonElement? Parse(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
