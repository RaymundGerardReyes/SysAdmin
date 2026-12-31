using System.Net;
using System.Net.Http.Headers;
using EduQuest.Infrastructure.ZohoExpense;
using Xunit;

namespace EduQuest.Integration.Tests.Billing;

/// <summary>How EduQuest reads Zoho's answers.</summary>
public sealed class ZohoExpenseClientAnswerUnitTests
{
    [Fact]
    public async Task A10_CreatedAnswer_IsReadIntoIdAndNumber()
    {
        var result = await CreateAsync(new(HttpStatusCode.Created,
            """{"code":0,"purchase_request":{"purchase_request_id":9001,"purchase_request_number":"PR-7","status":"draft"}}"""));
        Assert.Equal(ZohoOutcome.Ok, result.Outcome);
        Assert.Equal(new ZohoPurchaseRequest("9001", "PR-7", "draft"), result.Value);
    }

    [Fact]
    public async Task A12_BadRequest_ReturnsZohosMessage()
    {
        var result = await CreateAsync(new(HttpStatusCode.BadRequest, """{"code":15,"message":"Category is inactive."}"""));
        Assert.Equal(ZohoOutcome.Rejected, result.Outcome);
        Assert.Contains("Category is inactive.", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A13_Unauthorized_MeansSignInNeeded() =>
        Assert.Equal(ZohoOutcome.SignInNeeded,
            (await CreateAsync(new(HttpStatusCode.Unauthorized, """{"code":57,"message":"Not authorized"}"""))).Outcome);

    [Fact]
    public async Task A14_TooManyRequests_KeepsTheWaitTime()
    {
        var result = await CreateAsync(new(HttpStatusCode.TooManyRequests, "{}",
            r => r.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(600))));
        Assert.Equal((ZohoOutcome.RateLimited, TimeSpan.FromSeconds(600)), (result.Outcome, result.RetryAfter));
    }

    [Fact]
    public async Task A15_ServerError_IsAnUnknownResult() =>
        Assert.Equal(ZohoOutcome.Unknown, (await CreateAsync(new(HttpStatusCode.InternalServerError, "{}"))).Outcome);

    [Fact]
    public async Task A16_Timeout_IsUnknown_ButARefusedConnectionWasNeverSent()
    {
        var timeout = await CreateAsync(new(_ => throw new TaskCanceledException("late", new TimeoutException())));
        var refused = await CreateAsync(new(_ => throw new HttpRequestException(HttpRequestError.ConnectionError)));
        Assert.Equal((ZohoOutcome.Unknown, ZohoOutcome.NotSent), (timeout.Outcome, refused.Outcome));
    }

    [Theory]
    [InlineData("<html>Sign in</html>")]
    [InlineData("{\"purchase_request\":")]
    [InlineData("[]")]
    [InlineData("{\"purchase_request\":{}}")]
    public async Task A17_UnreadableSuccess_IsUnknown_NotSuccess(string body) =>
        Assert.Equal(ZohoOutcome.Unknown, (await CreateAsync(new(HttpStatusCode.OK, body))).Outcome);

    [Fact]
    public async Task A18_TokenAndRequest_NeverAppearInLogs()
    {
        var zoho = new ZohoClientHarness(HttpStatusCode.BadRequest, """{"message":"Supplier Zoho refused"}""");
        await CreateAsync(zoho);
        var log = zoho.Log.ToString();
        Assert.Contains("400", log, StringComparison.Ordinal);
        foreach (var secret in new[] { LocalTestZohoAccessTokenProvider.TestToken, "11269", "Chennai", "Supplier" })
            Assert.DoesNotContain(secret, log, StringComparison.Ordinal);
    }

    private static Task<ZohoResult<ZohoPurchaseRequest>> CreateAsync(ZohoClientHarness zoho) =>
        zoho.Client.CreateAsync(ZohoExpenseClientRequestUnitTests.ZohoRequestFor(), CancellationToken.None);
}
