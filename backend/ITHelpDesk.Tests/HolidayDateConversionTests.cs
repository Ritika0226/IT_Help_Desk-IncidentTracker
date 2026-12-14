using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Tests;

public sealed class HolidayDateConversionTests
{
    [Fact]
    public async Task HolidayDate_RoundTripsAsDateOnly()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var expected = new DateOnly(2026, 12, 25);
        db.Holidays.Add(new Holiday
        {
            Name = "Christmas",
            Date = expected
        });
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        var holiday = await db.Holidays.SingleAsync();

        Assert.Equal(expected, holiday.Date);
    }
}
