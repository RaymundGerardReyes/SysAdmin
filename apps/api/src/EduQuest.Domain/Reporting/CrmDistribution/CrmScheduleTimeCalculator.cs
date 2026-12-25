namespace EduQuest.Domain.Reporting.CrmDistribution;

/// <summary>
/// DST-safe IANA timezone scheduler for automated CRM Intelligence auto-send rules.
/// </summary>
public static class CrmScheduleTimeCalculator
{
    public static TimeZoneInfo ResolveTimeZone(string? ianaTimeZone)
    {
        var id = string.IsNullOrWhiteSpace(ianaTimeZone) ? "Asia/Manila" : ianaTimeZone.Trim();
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var winId))
                return TimeZoneInfo.FindSystemTimeZoneById(winId);
            throw new Domain.Common.DomainException("CRM_SCHEDULE_TZ_INVALID", $"Unrecognized IANA timezone '{id}'.");
        }
    }

    public static DateTimeOffset? ComputeNextRunUtc(
        CrmScheduleCadence cadence,
        int daysOfWeekMask,
        TimeOnly localSendTime,
        string ianaTimeZone,
        DateOnly effectiveFromDate,
        DateOnly? effectiveUntilDate,
        DateTimeOffset afterUtc)
    {
        if (effectiveUntilDate.HasValue && effectiveUntilDate.Value < effectiveFromDate)
            return null;

        var tz = ResolveTimeZone(ianaTimeZone);
        var localNow = TimeZoneInfo.ConvertTime(afterUtc, tz);
        var startDate = DateOnly.FromDateTime(localNow.DateTime);
        if (startDate < effectiveFromDate) startDate = effectiveFromDate;

        var maxDays = cadence == CrmScheduleCadence.Monthly ? 400 : 370;
        for (var offset = 0; offset <= maxDays; offset++)
        {
            var candidateDate = startDate.AddDays(offset);
            if (effectiveUntilDate.HasValue && candidateDate > effectiveUntilDate.Value)
                return null;

            if (!MatchesCadenceDate(cadence, daysOfWeekMask, effectiveFromDate, candidateDate))
                continue;

            var candidateUtc = ToUtcOffsetSafe(candidateDate, localSendTime, tz);
            if (candidateUtc > afterUtc)
                return candidateUtc;

            if (cadence == CrmScheduleCadence.Once && candidateDate == effectiveFromDate)
                return null;
        }

        return null;
    }

    public static IReadOnlyList<DateTimeOffset> PreviewUpcomingRunsUtc(
        CrmScheduleCadence cadence,
        int daysOfWeekMask,
        TimeOnly localSendTime,
        string ianaTimeZone,
        DateOnly effectiveFromDate,
        DateOnly? effectiveUntilDate,
        DateTimeOffset afterUtc,
        int count = 3)
    {
        var results = new List<DateTimeOffset>(count);
        var cursor = afterUtc;
        for (var i = 0; i < count; i++)
        {
            var next = ComputeNextRunUtc(cadence, daysOfWeekMask, localSendTime, ianaTimeZone, effectiveFromDate, effectiveUntilDate, cursor);
            if (!next.HasValue) break;
            results.Add(next.Value);
            if (cadence == CrmScheduleCadence.Once) break;
            cursor = next.Value.AddSeconds(1);
        }
        return results;
    }

    private static bool MatchesCadenceDate(
        CrmScheduleCadence cadence,
        int daysOfWeekMask,
        DateOnly effectiveFromDate,
        DateOnly candidateDate) =>
        cadence switch
        {
            CrmScheduleCadence.Once => candidateDate == effectiveFromDate,
            CrmScheduleCadence.Daily => true,
            CrmScheduleCadence.Weekly =>
                (daysOfWeekMask & (1 << (int)candidateDate.DayOfWeek)) != 0,
            CrmScheduleCadence.Monthly =>
                candidateDate.Day == Math.Min(effectiveFromDate.Day, DateTime.DaysInMonth(candidateDate.Year, candidateDate.Month)),
            _ => false
        };

    private static DateTimeOffset ToUtcOffsetSafe(DateOnly date, TimeOnly time, TimeZoneInfo tz)
    {
        var unspecified = date.ToDateTime(time, DateTimeKind.Unspecified);
        // Handle DST spring-forward skipped local wall-clock times by advancing until valid.
        while (tz.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddMinutes(30);
        }

        var offset = tz.IsAmbiguousTime(unspecified)
            ? tz.GetAmbiguousTimeOffsets(unspecified).Max()
            : tz.GetUtcOffset(unspecified);

        return new DateTimeOffset(unspecified, offset).ToUniversalTime();
    }
}
