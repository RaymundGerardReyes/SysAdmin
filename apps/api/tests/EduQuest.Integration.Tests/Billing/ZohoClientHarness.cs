using System.Net;
using System.Text;
using EduQuest.Infrastructure.ZohoExpense;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Integration.Tests.Billing;

internal sealed record SentRequest(HttpMethod Method, Uri Uri, string? Authorization, string Body);

/// <summary>A real client talking to an in-memory answer. Nothing leaves the process.</summary>
internal sealed class ZohoClientHarness : HttpMessageHandler, IHttpClientFactory, ILogger<ZohoExpenseClient>
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;

    public ZohoClientHarness(HttpStatusCode status, string body, Action<HttpResponseMessage>? adjust = null)
        : this(_ => Respond(status, body, adjust))
    {
    }

    public ZohoClientHarness(Func<HttpRequestMessage, HttpResponseMessage> answer)
    {
        _answer = answer;
        Client = new ZohoExpenseClient(this, new LocalTestZohoAccessTokenProvider(), Options.Create(new ZohoExpenseOptions
        {
            Enabled = true, BaseUrl = "http://localhost:9/expense/v1", OrganizationId = "org-1"
        }), this);
    }

    public ZohoExpenseClient Client { get; }
    public List<SentRequest> Sent { get; } = [];
    public StringBuilder Log { get; } = new();

    public HttpClient CreateClient(string name) =>
        new(this, disposeHandler: false) { BaseAddress = new Uri("http://localhost:9/expense/v1/") };

    public static HttpResponseMessage Respond(HttpStatusCode status, string body, Action<HttpResponseMessage>? adjust = null)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        adjust?.Invoke(response);
        return response;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        request.Headers.TryGetValues("Authorization", out var authorization);
        Sent.Add(new SentRequest(request.Method, request.RequestUri!, authorization?.Single(), body));
        return _answer(request);
    }

    IDisposable? ILogger.BeginScope<TState>(TState state) => null;
    bool ILogger.IsEnabled(LogLevel logLevel) => true;
    void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Log.AppendLine(formatter(state, exception)).AppendLine(exception?.ToString());
}
