using ITHelpDesk.Infrastructure.Services;

namespace ITHelpDesk.Tests;

public class SlaCalculatorTests
{
    private readonly SlaCalculator _sut = new();

    [Fact]
    public void AddBusinessMinutes_SameDayWithinHours_AddsDirectly()
    {
        var start = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc); // Monday 10:00
        var deadline = _sut.AddBusinessMinutes(start, 90, []);

        Assert.Equal(new DateTime(2026, 12, 7, 11, 30, 0, DateTimeKind.Utc), deadline);
    }

    [Fact]
    public void AddBusinessMinutes_AfterHours_StartsNextBusinessMorning()
    {
        var start = new DateTime(2026, 12, 7, 20, 0, 0, DateTimeKind.Utc); // Monday 20:00
        var deadline = _sut.AddBusinessMinutes(start, 60, []);

        Assert.Equal(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc), deadline); // Tuesday 10:00
    }

    [Fact]
    public void AddBusinessMinutes_SpansWeekend_SkipsSaturdayAndSunday()
    {
        var fridayLate = new DateTime(2026, 12, 11, 17, 30, 0, DateTimeKind.Utc); // Friday 17:30
        var deadline = _sut.AddBusinessMinutes(fridayLate, 60, []);

        Assert.Equal(new DateTime(2026, 12, 14, 9, 30, 0, DateTimeKind.Utc), deadline); // Monday 09:30
    }

    [Fact]
    public void AddBusinessMinutes_SkipsConfiguredHolidays()
    {
        var monday = new DateTime(2026, 12, 7, 17, 30, 0, DateTimeKind.Utc);
        var tuesdayHoliday = new DateOnly(2026, 12, 8);

        var deadline = _sut.AddBusinessMinutes(monday, 60, [tuesdayHoliday]);

        Assert.Equal(new DateTime(2026, 12, 9, 9, 30, 0, DateTimeKind.Utc), deadline); // Wednesday 09:30
    }

    [Fact]
    public void CalculateElapsedBusinessMinutes_AcrossWeekend_CountsOnlyWorkHours()
    {
        var friday = new DateTime(2026, 12, 11, 16, 0, 0, DateTimeKind.Utc); // 2h left on Friday
        var monday = new DateTime(2026, 12, 14, 11, 0, 0, DateTimeKind.Utc); // +2h on Monday

        var elapsed = _sut.CalculateElapsedBusinessMinutes(friday, monday, []);

        Assert.Equal(240, elapsed);
    }
}
