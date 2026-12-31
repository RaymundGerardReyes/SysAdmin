using System.Net;
using System.Text;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.ZohoBigin;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.UnitTests;

public sealed class ZohoBiginApiClientUnitTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responder(request, Requests.Count));
        }
    }

    private sealed class StubFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    [Fact]
    public async Task GetPageAsync_Handles204NoContent_AndUsesStrictGetWithZohoOAuthHeader()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NoContent));
        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));

        var res = await client.GetPageAsync(
            ZohoBiginDataCenter.Us,
            "Tasks/deleted?type=all&page=1&per_page=200",
            _ => Task.FromResult(Result.Success("tok-123")),
            null,
            null,
            true,
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Empty(res.Value.Records);
        Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
        Assert.Equal("Zoho-oauthtoken tok-123", handler.Requests[0].Headers.GetValues("Authorization").Single());
        Assert.Contains("/bigin/v2/Tasks/deleted?type=all", handler.Requests[0].RequestUri!.ToString());
    }

    [Fact]
    public async Task GetPageAsync_Handles304NotModified_WithIfModifiedSinceHeader()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotModified));
        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var ims = new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.FromHours(8));

        var res = await client.GetPageAsync(
            ZohoBiginDataCenter.Eu,
            "Tasks?fields=Subject",
            _ => Task.FromResult(Result.Success("tok-eu")),
            null,
            ims,
            false,
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.True(res.Value.NotModified);
        Assert.StartsWith("https://www.zohoapis.eu/bigin/v2/", handler.Requests[0].RequestUri!.ToString());
        Assert.True(handler.Requests[0].Headers.Contains("If-Modified-Since"));
    }

    [Fact]
    public async Task FetchAllPagesAsync_SwitchesToPageTokenWhenMoreRecordsIsTrue()
    {
        var handler = new StubHandler((req, call) =>
        {
            var json = call == 1
                ? """{"data":[{"id":"1"}],"info":{"more_records":true,"next_page_token":"tok_page_2"}}"""
                : """{"data":[{"id":"2"}],"info":{"more_records":false,"next_page_token":null}}""";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        });

        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var res = await client.FetchAllPagesAsync(
            ZohoBiginDataCenter.Us,
            "Pipelines",
            "fields=Deal_Name",
            _ => Task.FromResult(Result.Success("tok-1")),
            null,
            null,
            true,
            null,
            5,
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(2, res.Value.Records.Count);
        Assert.Contains("page=1&per_page=200", handler.Requests[0].RequestUri!.Query);
        Assert.Contains("page_token=tok_page_2&per_page=200", handler.Requests[1].RequestUri!.Query);
        Assert.DoesNotContain("&page=", handler.Requests[1].RequestUri!.Query);
    }

    [Fact]
    public async Task GetPageAsync_RetriesOnceOn401WithRefreshedToken()
    {
        var handler = new StubHandler((_, call) =>
            call == 1
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("""{"code":"INVALID_OAUTHTOKEN","message":"expired"}""", Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"data":[{"id":"9"}],"info":{"more_records":false}}""", Encoding.UTF8, "application/json") });

        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var res = await client.GetPageAsync(
            ZohoBiginDataCenter.Us,
            "Tasks?fields=Subject",
            _ => Task.FromResult(Result.Success("expired-tok")),
            _ => Task.FromResult(Result.Success("fresh-tok")),
            null,
            true,
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Single(res.Value.Records);
        Assert.Equal("Zoho-oauthtoken fresh-tok", handler.Requests[1].Headers.GetValues("Authorization").Single());
    }

    [Fact]
    public void OAuthService_EnforcesFourRefreshesPerMinuteCeiling()
    {
        ZohoBiginOAuthService.ResetThrottleWindowForTests();
        var svc = new ZohoBiginOAuthService(
            new StubFactory(new HttpClient()),
            null!,
            Options.Create(new ZohoBiginOptions { Enabled = true, ClientId = "cid" }),
            TimeProvider.System);

        var t0 = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        Assert.True(svc.TryAcquireRefreshSlot(t0));
        Assert.True(svc.TryAcquireRefreshSlot(t0.AddSeconds(5)));
        Assert.True(svc.TryAcquireRefreshSlot(t0.AddSeconds(10)));
        Assert.True(svc.TryAcquireRefreshSlot(t0.AddSeconds(15)));
        Assert.False(svc.TryAcquireRefreshSlot(t0.AddSeconds(20)));
        Assert.True(svc.TryAcquireRefreshSlot(t0.AddSeconds(61)));
    }

    [Fact]
    public async Task UT042_GetPageAsync_401ScopeMismatch_ReturnsForbiddenWithoutRefreshing()
    {
        var refreshCalled = false;
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("""{"code":"OAUTH_SCOPE_MISMATCH","message":"Missing scope"}""", Encoding.UTF8, "application/json")
        });
        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var res = await client.GetPageAsync(
            ZohoBiginDataCenter.Us, "Tasks?fields=Subject",
            _ => Task.FromResult(Result.Success("tok")),
            _ => { refreshCalled = true; return Task.FromResult(Result.Success("new")); },
            null, true, CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("ZBIGIN_OAUTH_SCOPE_MISMATCH", res.Error.Code);
        Assert.False(refreshCalled);
    }

    [Fact]
    public async Task UT043_GetPageAsync_429TooManyRequests_RetriesAndSucceeds()
    {
        var handler = new StubHandler((_, call) => call == 1
            ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"data":[{"id":"42"}],"info":{"more_records":false}}""", Encoding.UTF8, "application/json") });

        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var res = await client.GetPageAsync(ZohoBiginDataCenter.Us, "Tasks?fields=Subject", _ => Task.FromResult(Result.Success("tok")), null, null, true, CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.Single(res.Value.Records);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task UT044_FetchAllPagesAsync_StopsEarlyWhenWatermarkPredicateMatches()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"data":[{"id":"new"},{"id":"old"}],"info":{"more_records":true,"next_page_token":"p2"}}""", Encoding.UTF8, "application/json")
        });
        var client = new ZohoBiginApiClient(new StubFactory(new HttpClient(handler)), Options.Create(new ZohoBiginOptions()));
        var res = await client.FetchAllPagesAsync(
            ZohoBiginDataCenter.Us, "Tasks", "fields=Subject",
            _ => Task.FromResult(Result.Success("tok")), null, null, true,
            el => el.GetProperty("id").GetString() == "old", 5, CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Single(res.Value.Records);
        Assert.Single(handler.Requests);
    }
}
