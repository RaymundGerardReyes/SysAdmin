using System.Text;
using EduQuest.Application.Abstractions.Billing;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Infrastructure.Billing;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class RenewalSummaryTests
{
    [Theory]
    [InlineData(BillingCycle.Monthly, "2027-01-31", "2027-02-27")]
    [InlineData(BillingCycle.Quarterly, "2026-12-04", "2027-03-03")]
    [InlineData(BillingCycle.Annual, "2026-12-04", "2027-12-03")]
    public void ExpectedPeriod_CoversOneBillingCycle(BillingCycle cycle, string due, string expectedEnd)
    {
        var period = RenewalSchedule.ExpectedPeriod(DateOnly.Parse(due), cycle);

        Assert.Equal(DateOnly.Parse(due), period!.StartDate);
        Assert.Equal(DateOnly.Parse(expectedEnd), period.EndDate);
    }

    [Fact]
    public void OneTimeCharge_HasNoPeriod_AndReferenceIsStableWithinTheDueMonth()
    {
        Assert.Null(RenewalSchedule.ExpectedPeriod(new DateOnly(2026, 12, 4), BillingCycle.OneTime));
        Assert.Equal("EQ-SUB-00001-2026-12", RenewalSchedule.ReferenceFor("SUB-00001", new DateOnly(2026, 12, 4)));
        Assert.Equal("EQ-SUB-00001-2026-12", RenewalSchedule.ReferenceFor("SUB-00001", new DateOnly(2026, 12, 6)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Renderer_ProducesAPdf_WithFullOrMissingDetails(bool complete)
    {
        var bytes = new RenewalSummaryPdfRenderer().Render(new RenewalSummaryDocument(
            "EQ-SUB-00001-2026-12", new DateOnly(2026, 11, 27), "Zoho Bigin", "Premier", "Monthly", 11269.44m, "PHP",
            new DateOnly(2026, 12, 4),
            complete ? new DateOnly(2026, 12, 4) : null, complete ? new DateOnly(2027, 1, 3) : null,
            complete ? "SP-001 - Systems and Platform" : null, complete ? "Zoho" : null,
            complete ? new string('A', 300) : null, "Non-VAT"));

        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        Assert.Contains("not an official receipt", RenewalSummaryPdfRenderer.Disclaimer, StringComparison.Ordinal);
        if (Environment.GetEnvironmentVariable("EDUQUEST_PDF_SAMPLE_DIR") is { Length: > 0 } dir)
            File.WriteAllBytes(Path.Combine(dir, complete ? "complete.pdf" : "missing.pdf"), bytes);
    }
}
