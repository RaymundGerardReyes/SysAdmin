using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EduQuest.Integration.Tests.Billing;

internal sealed class ZohoRecord
{
    public required string Id { get; init; }
    public required string Reference { get; init; }
    public required decimal Price { get; init; }
    public required string CategoryId { get; init; }
    public required string Notes { get; init; }
    public string Status { get; set; } = "draft";
}

/// <summary>A small stand-in for Zoho that remembers what it was given.</summary>
internal sealed class InMemoryZoho : HttpMessageHandler
{
    private readonly Lock _gate = new();

    public List<ZohoRecord> Records { get; } = [];
    public List<string> Calls { get; } = [];

    /// <summary>Runs before Zoho saves anything. Return an answer to refuse the call.</summary>
    public Func<string, HttpResponseMessage?> Before { get; set; } = _ => null;

    /// <summary>Runs after a new request was saved, so the answer can be lost.</summary>
    public Action AfterSaving { get; set; } = () => { };
    public TimeSpan Delay { get; set; }

    public int CountOf(string call) => Calls.Count(c => c == call);

    public ZohoRecord Add(string reference)
    {
        var record = new ZohoRecord { Id = $"{9001 + Records.Count}", Reference = reference, Price = 1, CategoryId = "x", Notes = "" };
        Records.Add(record);
        return record;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Delay > TimeSpan.Zero) await Task.Delay(Delay, cancellationToken);
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var path = request.RequestUri!.AbsolutePath;
        var call = request.Method == HttpMethod.Get ? "find" : path.EndsWith("/submit", StringComparison.Ordinal) ? "submit" : "create";

        lock (_gate)
        {
            Calls.Add(call);
            if (Before(call) is { } refused) return refused;
            return call switch
            {
                "find" => Find(Uri.UnescapeDataString(Regex.Match(request.RequestUri.Query, "reference_number=([^&]*)").Groups[1].Value)),
                "submit" => Submit(path.Split('/')[^2]),
                _ => Create(body)
            };
        }
    }

    public static HttpResponseMessage Answer(HttpStatusCode status, object? body = null) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body ?? new { code = 1, message = "Stopped by the test." })) };

    private HttpResponseMessage Find(string reference) => Answer(HttpStatusCode.OK, new
    {
        purchase_requests = Records.Where(r => r.Reference == reference).Select(Show)
    });

    private HttpResponseMessage Submit(string id)
    {
        var record = Records.Single(r => r.Id == id);
        if (record.Status != "draft") return Answer(HttpStatusCode.BadRequest, new { code = 2, message = "Already submitted." });
        record.Status = "submitted";
        return Answer(HttpStatusCode.OK, new { code = 0, message = "Submitted" });
    }

    private HttpResponseMessage Create(string body)
    {
        var json = JsonDocument.Parse(Regex.Match(
            body, "name=\"?JSONString\"?\\r\\n\\r\\n(.*?)\\r\\n--", RegexOptions.Singleline).Groups[1].Value).RootElement;
        var item = json.GetProperty("line_items")[0];
        var record = new ZohoRecord
        {
            Id = $"{9001 + Records.Count}",
            Reference = json.GetProperty("reference_number").GetString()!,
            Price = item.GetProperty("price").GetDecimal(),
            CategoryId = item.GetProperty("account_id").GetString()!,
            Notes = json.GetProperty("notes").GetString()!
        };
        Records.Add(record);
        AfterSaving();
        return Answer(HttpStatusCode.Created, new { code = 0, purchase_request = Show(record) });
    }

    private static object Show(ZohoRecord r) => new
    {
        purchase_request_id = r.Id, purchase_request_number = $"PR-{r.Id}", reference_number = r.Reference, status = r.Status
    };
}
