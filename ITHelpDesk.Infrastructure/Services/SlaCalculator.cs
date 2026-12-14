using ITHelpDesk.Application.Interfaces;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class SlaCalculator : ISlaCalculator
{
    private static readonly TimeSpan DefaultWorkStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan DefaultWorkEnd = TimeSpan.FromHours(18);

    public DateTime AddBusinessMinutes(
        DateTime startUtc,
        int businessMinutes,
        IReadOnlyCollection<DateOnly> holidays,
        TimeSpan? workStartLocal = null,
        TimeSpan? workEndLocal = null,
        string? timeZoneId = null)
    {
        var utcStart = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);
        if (businessMinutes <= 0)
        {
            return utcStart;
        }

        var tz = ResolveTimeZone(timeZoneId);
        var startHour = workStartLocal ?? DefaultWorkStart;
        var endHour = workEndLocal ?? DefaultWorkEnd;
        var holidaySet = holidays as ISet<DateOnly> ?? holidays.ToHashSet();

        var local = TimeZoneInfo.ConvertTimeFromUtc(utcStart, tz);
        double remainingMinutes = businessMinutes;

        while (remainingMinutes > 0)
        {
            var date = DateOnly.FromDateTime(local);

            if (!IsBusinessDay(date, holidaySet))
            {
                local = date.AddDays(1).ToDateTime(TimeOnly.FromTimeSpan(startHour));
                continue;
            }

            var dayStart = date.ToDateTime(TimeOnly.FromTimeSpan(startHour));
            var dayEnd = date.ToDateTime(TimeOnly.FromTimeSpan(endHour));

            if (local < dayStart)
            {
                local = dayStart;
            }
            else if (local >= dayEnd)
            {
                local = date.AddDays(1).ToDateTime(TimeOnly.FromTimeSpan(startHour));
                continue;
            }

            var availableToday = (dayEnd - local).TotalMinutes;
            if (remainingMinutes <= availableToday)
            {
                local = local.AddMinutes(remainingMinutes);
                remainingMinutes = 0;
            }
            else
            {
                remainingMinutes -= availableToday;
                local = date.AddDays(1).ToDateTime(TimeOnly.FromTimeSpan(startHour));
            }
        }

        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz);
    }

    public int CalculateElapsedBusinessMinutes(
        DateTime startUtc,
        DateTime endUtc,
        IReadOnlyCollection<DateOnly> holidays,
        TimeSpan? workStartLocal = null,
        TimeSpan? workEndLocal = null,
        string? timeZoneId = null)
    {
        var utcStart = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);
        var utcEnd = DateTime.SpecifyKind(endUtc, DateTimeKind.Utc);
        if (utcEnd <= utcStart)
        {
            return 0;
        }

        var tz = ResolveTimeZone(timeZoneId);
        var startHour = workStartLocal ?? DefaultWorkStart;
        var endHour = workEndLocal ?? DefaultWorkEnd;
        var holidaySet = holidays as ISet<DateOnly> ?? holidays.ToHashSet();

        var localStart = TimeZoneInfo.ConvertTimeFromUtc(utcStart, tz);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(utcEnd, tz);

        double totalMinutes = 0;
        var currentDate = DateOnly.FromDateTime(localStart);
        var endDate = DateOnly.FromDateTime(localEnd);

        while (currentDate <= endDate)
        {
            if (IsBusinessDay(currentDate, holidaySet))
            {
                var windowStart = currentDate.ToDateTime(TimeOnly.FromTimeSpan(startHour));
                var windowEnd = currentDate.ToDateTime(TimeOnly.FromTimeSpan(endHour));

                var effectiveStart = localStart > windowStart ? localStart : windowStart;
                var effectiveEnd = localEnd < windowEnd ? localEnd : windowEnd;

                if (effectiveEnd > effectiveStart)
                {
                    totalMinutes += (effectiveEnd - effectiveStart).TotalMinutes;
                }
            }

            currentDate = currentDate.AddDays(1);
        }

        return (int)Math.Round(totalMinutes, MidpointRounding.AwayFromZero);
    }

    private static bool IsBusinessDay(DateOnly date, ISet<DateOnly> holidays)
    {
        return date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) &&
               !holidays.Contains(date);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
