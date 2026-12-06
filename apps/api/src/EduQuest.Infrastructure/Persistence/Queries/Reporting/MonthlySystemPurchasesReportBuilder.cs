using System.Globalization;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Features.Reporting.Exports;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Queries.Reporting;

internal sealed class MonthlySystemPurchasesReportBuilder(
    NpgsqlDataSource dataSource,
    EduQuestDbContext dbContext)
{
    private const int MaxRows = 25_000;

    private sealed record PurchaseRow(
        string PaymentBusinessId,
        DateOnly PaidOnDate,
        Guid SubscriptionId,
        string SubscriptionBusinessId,
        string ServiceBusinessId,
        string ServiceName,
        string Vendor,
        string Category,
        string PlanName,
        decimal ExpectedAmount,
        DateOnly PeriodStart,
        DateOnly PeriodEnd,
        decimal Amount,
        string CurrencyCode,
        string PaymentMethod,
        string? ReferenceNumber,
        string RecordedByActorId,
        string LedgerStatus,
        bool IsActiveSpend);

    public async Task<ReportDocument> BuildAsync(
        ReportExportRequest request,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var year = request.Year ?? utcNow.Year;
        var month = request.Month ?? utcNow.Month;
        var periodStart = new DateOnly(year, month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var periodLabel = $"{year:D4}-{month:D2}";

        var cyclesBySub = (await dbContext.Subscriptions.AsNoTracking()
            .Select(s => new { s.Id, s.Cycle })
            .ToListAsync(ct))
            .ToDictionary(x => x.Id, x => x.Cycle.ToString());

        var rows = await LoadPurchasesAsync(periodStart, periodEnd, request.IncludeVoided, ct);
        var activeRows = rows.Where(r => r.IsActiveSpend).ToList();
        var excludedCount = rows.Count - activeRows.Count;

        var currencyTotals = activeRows
            .GroupBy(r => r.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => $"{g.Key} {g.Sum(x => x.Amount):N2}")
            .ToList();

        var bySystemRows = activeRows
            .GroupBy(r => (r.ServiceBusinessId, r.ServiceName, r.Vendor, r.Category, r.CurrencyCode))
            .OrderByDescending(g => g.Sum(x => x.Amount))
            .ThenBy(g => g.Key.ServiceName, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var totalPaid = g.Sum(x => x.Amount);
                var expectedTotal = g.GroupBy(x => x.SubscriptionId).Sum(sg => sg.First().ExpectedAmount);
                return (IReadOnlyList<object?>)[
                    g.Key.ServiceBusinessId, g.Key.ServiceName, g.Key.Vendor, g.Key.Category, g.Key.CurrencyCode,
                    g.Count(), totalPaid, expectedTotal, totalPaid - expectedTotal
                ];
            })
            .ToList();

        var detailRows = rows
            .Select(r => (IReadOnlyList<object?>)[
                r.PaymentBusinessId, r.PaidOnDate, r.ServiceName, r.SubscriptionBusinessId, r.PlanName,
                cyclesBySub.GetValueOrDefault(r.SubscriptionId, "Recurring"),
                $"{r.PeriodStart:yyyy-MM-dd} to {r.PeriodEnd:yyyy-MM-dd}",
                r.Amount, r.CurrencyCode, r.PaymentMethod, r.ReferenceNumber ?? string.Empty,
                r.LedgerStatus, r.RecordedByActorId
            ])
            .ToList();

        var kpis = new List<ReportKpiItem>
        {
            new("Billing Period", periodLabel, $"{periodStart:MMM d} – {periodEnd:MMM d, yyyy}"),
            new("Posted Purchases", activeRows.Count.ToString(CultureInfo.InvariantCulture), $"{bySystemRows.Count} system/currency group(s)"),
            new("Net Spend by Currency", currencyTotals.Count > 0 ? string.Join(" | ", currencyTotals) : "0.00", "Active posted entries only"),
            new("Voided Entries", excludedCount.ToString(CultureInfo.InvariantCulture), request.IncludeVoided ? "Shown in ledger detail" : "Excluded from export")
        };

        var sections = new List<ReportTableSection>
        {
            new("Spend by System", $"Monthly System Purchases Summary ({periodLabel})", [
                new("Service ID"), new("System Name"), new("Vendor"), new("Category"), new("Currency"),
                new("Purchases", ReportColumnKind.Integer), new("Total Paid", ReportColumnKind.Decimal),
                new("Expected Recurring", ReportColumnKind.Decimal), new("Variance", ReportColumnKind.Decimal)
            ], bySystemRows),
            new("Purchase Ledger", $"Monthly Purchase Ledger Detail ({periodLabel})", [
                new("Payment ID"), new("Paid Date", ReportColumnKind.Date), new("System Name"), new("Subscription ID"),
                new("Plan"), new("Cycle"), new("Covered Period"),
                new("Amount", ReportColumnKind.Decimal), new("Currency"), new("Method"),
                new("Reference #"), new("Ledger Status"), new("Recorded By")
            ], detailRows)
        };

        return new ReportDocument(
            ReportCatalogKeys.MonthlySystemPurchases,
            $"Monthly System Purchases Report ({periodLabel})",
            "Currency-safe system purchase totals & append-only payment ledger",
            periodLabel,
            actorId,
            utcNow,
            kpis,
            sections,
            activeRows.Count);
    }

    private async Task<List<PurchaseRow>> LoadPurchasesAsync(
        DateOnly startDate,
        DateOnly endDate,
        bool includeVoided,
        CancellationToken ct)
    {
        const string sql = """
            SELECT p.payment_business_id, p.paid_on_date, sub.id, sub.subscription_business_id,
                   s.service_business_id, s.name, coalesce(s.provider_vendor, 'N/A'), s.category,
                   sub.plan_name, sub.expected_amount, p.period_start_date, p.period_end_date,
                   p.amount, p.currency_code, p.payment_method, p.reference_number, p.recorded_by_actor_id,
                   p.entry_status,
                   EXISTS (SELECT 1 FROM billing.payments vp WHERE vp.voided_payment_id = p.id) AS is_voided_original
            FROM billing.payments p
            INNER JOIN billing.subscriptions sub ON sub.id = p.subscription_id
            INNER JOIN access.services s ON s.id = sub.service_id
            WHERE p.paid_on_date >= @startDate AND p.paid_on_date <= @endDate
              AND (@includeVoided = true OR (p.entry_status = @recordedStatus AND NOT EXISTS (SELECT 1 FROM billing.payments vp WHERE vp.voided_payment_id = p.id)))
            ORDER BY p.paid_on_date DESC, p.payment_business_id DESC
            LIMIT @limit;
            """;

        var list = new List<PurchaseRow>();
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("startDate", startDate);
        cmd.Parameters.AddWithValue("endDate", endDate);
        cmd.Parameters.AddWithValue("includeVoided", includeVoided);
        cmd.Parameters.AddWithValue("recordedStatus", (int)PaymentStatus.Recorded);
        cmd.Parameters.AddWithValue("limit", MaxRows);

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var entryStatus = (PaymentStatus)r.GetInt32(17);
            var isVoidedOriginal = r.GetBoolean(18);
            var ledgerStatus = entryStatus == PaymentStatus.VoidEntry
                ? "Void Reversal"
                : isVoidedOriginal ? "Voided Original" : "Posted";
            var isActive = entryStatus == PaymentStatus.Recorded && !isVoidedOriginal;

            list.Add(new PurchaseRow(
                r.GetString(0), r.GetFieldValue<DateOnly>(1), r.GetGuid(2), r.GetString(3),
                r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7),
                r.GetString(8), r.GetDecimal(9), r.GetFieldValue<DateOnly>(10), r.GetFieldValue<DateOnly>(11),
                r.GetDecimal(12), r.GetString(13), r.GetString(14),
                r.IsDBNull(15) ? null : r.GetString(15), r.GetString(16), ledgerStatus, isActive));
        }

        return list;
    }
}
