using EduQuest.Infrastructure.ZohoExpense;
using Xunit;

namespace EduQuest.Integration.Tests.Billing;

public sealed class ZohoExpenseOptionsUnitTests
{
    [Theory]
    [InlineData("http://localhost:9100/expense/v1", true)]
    [InlineData("http://127.0.0.1:9100", true)]
    [InlineData("https://www.zohoapis.com/expense/v1", false)]
    [InlineData("http://localhost.example.com", false)]
    [InlineData("http://localhost@example.com", false)]
    [InlineData("", false)]
    public void WhenEnabled_OnlyAnAddressOnThisComputerIsAccepted(string baseUrl, bool accepted) =>
        Assert.Equal(accepted, new ZohoExpenseOptionsValidator()
            .Validate(null, new ZohoExpenseOptions { Enabled = true, BaseUrl = baseUrl, OrganizationId = "org-1" }).Succeeded);

    [Fact]
    public void WhenDisabled_NothingIsRequired() =>
        Assert.True(new ZohoExpenseOptionsValidator().Validate(null, new ZohoExpenseOptions()).Succeeded);
}
