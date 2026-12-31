using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Infrastructure.Billing;
using EduQuest.Infrastructure.ZohoExpense;
using Xunit;
using static EduQuest.Integration.Tests.Billing.BillingTestData;

namespace EduQuest.Integration.Tests.Billing;

/// <summary>What EduQuest sends to Zoho.</summary>
public sealed class ZohoExpenseClientRequestUnitTests
{
    private const string CreatedJson = """{"code":0,"purchase_request":{"purchase_request_id":"9001","purchase_request_number":"PR-7","status":"draft"}}""";

    [Fact]
    public async Task A01_Create_UsesTheRightMethodPathAndOrganization()
    {
        var sent = await CreateAsync();
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/expense/v1/purchaserequests?organization_id=org-1", sent.Uri.PathAndQuery);
    }

    [Fact]
    public async Task A02_Authorization_HasZohosFormat() =>
        Assert.Equal("Zoho-oauthtoken local-test-token", (await CreateAsync()).Authorization);

    [Fact]
    public async Task A03_JsonPart_HasOneCorrectLineItem()
    {
        var json = JsonPart(await CreateAsync());
        var item = Assert.Single(json.GetProperty("line_items").EnumerateArray());
        Assert.Equal("Zoho Bigin, Premier", item.GetProperty("name").GetString());
        Assert.Equal(1, item.GetProperty("quantity").GetInt32());
        Assert.Equal("cat-1", item.GetProperty("account_id").GetString());
        Assert.Equal("cur-1", item.GetProperty("currency_id").GetString());
        Assert.Equal("2027-03-15", json.GetProperty("expected_date").GetString());
        Assert.Equal("EQ-SUB-00001-2027-03", json.GetProperty("reference_number").GetString());
    }

    [Fact]
    public async Task A04_Pdf_IsAttachedWithTheRightNameAndType()
    {
        var body = (await CreateAsync()).Body;
        Assert.Contains("name=\"attachment[]\"", body.Replace("name=attachment[]", "name=\"attachment[]\"", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("EQ-SUB-00001-2027-03-renewal-summary.pdf", body, StringComparison.Ordinal);
        Assert.Contains("Content-Type: application/pdf", body, StringComparison.Ordinal);
        Assert.Contains("%PDF-", body, StringComparison.Ordinal);
    }

    [Fact]
    public void A05_Reference_FitsZohosFiftyCharacters() =>
        Assert.InRange(RenewalSchedule.ReferenceFor("SUB-" + new string('9', 28), Due).Length, 1, 50);

    [Fact]
    public async Task A06_Amount_IsSentAsAnExactNumber()
    {
        var price = JsonPart(await CreateAsync()).GetProperty("line_items")[0].GetProperty("price");
        Assert.Equal(JsonValueKind.Number, price.ValueKind);
        Assert.Equal("11269.44", price.GetRawText());
    }

    [Fact]
    public async Task A07_AccentsQuotesAndAmpersands_ArriveUnchanged()
    {
        var json = JsonPart(await CreateAsync(Copy(service: "Café \"Niño\" & Sons", supplier: "Peña & Co.")));
        Assert.Equal("Café \"Niño\" & Sons, Premier", json.GetProperty("line_items")[0].GetProperty("name").GetString());
        Assert.Contains("Supplier: Peña & Co.", json.GetProperty("notes").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A08_Search_EncodesSpecialCharacters()
    {
        var zoho = new ZohoClientHarness(HttpStatusCode.OK, """{"purchase_requests":[]}""");
        var result = await zoho.Client.FindByReferenceAsync("EQ 1&organization_id=evil#x", CancellationToken.None);
        Assert.Equal((ZohoOutcome.Ok, null), (result.Outcome, result.Value));
        Assert.Equal("?organization_id=org-1&reference_number=EQ%201%26organization_id%3Devil%23x", zoho.Sent.Single().Uri.Query);
    }

    [Fact]
    public async Task A09_Search_DoesNotAcceptANearMatch()
    {
        var zoho = new ZohoClientHarness(HttpStatusCode.OK, """
            {"purchase_requests":[
              {"purchase_request_id":"1","reference_number":"EQ-SUB-00001-2027-030"},
              {"purchase_request_id":"2","reference_number":"eq-sub-00001-2027-03"}]}
            """);
        Assert.Null((await zoho.Client.FindByReferenceAsync("EQ-SUB-00001-2027-03", CancellationToken.None)).Value);
    }

    [Fact]
    public async Task A11_Submit_IsASeparateCallWithTheZohoId()
    {
        var zoho = new ZohoClientHarness(HttpStatusCode.OK, """{"code":0,"message":"done"}""");
        Assert.Equal(ZohoOutcome.Ok, (await zoho.Client.SubmitAsync("9001", CancellationToken.None)).Outcome);
        var sent = zoho.Sent.Single();
        Assert.Equal((HttpMethod.Post, "/expense/v1/purchaserequests/9001/submit"), (sent.Method, sent.Uri.AbsolutePath));
    }

    private static async Task<SentRequest> CreateAsync(PurchaseRequestBill? bill = null)
    {
        var zoho = new ZohoClientHarness(HttpStatusCode.Created, CreatedJson);
        await zoho.Client.CreateAsync(ZohoRequestFor(bill), CancellationToken.None);
        return zoho.Sent.Single();
    }

    internal static ZohoNewPurchaseRequest ZohoRequestFor(PurchaseRequestBill? bill = null) =>
        ZohoPurchaseRequestContent.Build(Request(bill), "cat-1", "cur-1", new RenewalSummaryPdfRenderer(), Due.AddDays(-7));

    private static JsonElement JsonPart(SentRequest sent)
    {
        var match = Regex.Match(sent.Body, "name=\"?JSONString\"?\\r\\n\\r\\n(.*?)\\r\\n--", RegexOptions.Singleline);
        Assert.True(match.Success, "The JSONString part is missing.");
        return JsonDocument.Parse(match.Groups[1].Value).RootElement.Clone();
    }
}
