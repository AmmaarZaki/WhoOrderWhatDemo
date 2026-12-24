using WhoOrderWhat.Shared.Helpers;

namespace WhoOrderWhat.UnitTests.Helpers;

public class DateResolverTests
{
    [Theory]
    [InlineData("5/7/2026", 2026, 7, 5)]
    [InlineData("05/07/2026", 2026, 7, 5)]
    [InlineData("5 July 2026", 2026, 7, 5)]
    [InlineData("2026-07-20", 2026, 7, 20)]
    public void ResolveRelativeDate_ParsesExplicitDatesDayFirst(string date, int year, int month, int day)
    {
        //Act
        var result = DateResolver.ResolveRelativeDate(date);

        //Assert
        Assert.Equal(new DateTime(year, month, day), result!.Value.Date);
    }

    [Theory]
    [InlineData("June 20", 2027, 6, 20)]      // already passed, so next year
    [InlineData("5 January", 2027, 1, 5)]
    [InlineData("23 Dec", 2026, 12, 23)]      // today still counts
    [InlineData("29 February", 2028, 2, 29)]  // next leap year
    public void ResolveRelativeDate_ReadsYearlessDatesAsTheNextOccurrence(string date, int year, int month, int day)
    {
        //Act
        var result = DateResolver.ResolveRelativeDate(date, new DateTime(2026, 12, 23));

        //Assert
        Assert.Equal(new DateTime(year, month, day), result);
    }

    [Theory]
    [InlineData("today", 23)]
    [InlineData("Tomorrow", 24)]
    [InlineData("day after tomorrow", 25)]
    [InlineData("wednesday", 30)]             // 23 December 2026 is a Wednesday
    [InlineData("friday", 25)]
    public void ResolveRelativeDate_CountsFromTheVisitorsToday(string date, int day)
    {
        //Act
        var result = DateResolver.ResolveRelativeDate(date, new DateTime(2026, 12, 23));

        //Assert
        Assert.Equal(new DateTime(2026, 12, day), result);
        Assert.Equal(DateTimeKind.Unspecified, result!.Value.Kind);
    }

    [Fact]
    public void ResolveRelativeDate_ResolvesTomorrow()
    {
        //Act
        var result = DateResolver.ResolveRelativeDate("tomorrow");

        //Assert
        Assert.Equal(DateTime.UtcNow.Date.AddDays(1), result!.Value.Date);
    }

    [Fact]
    public void ResolveRelativeDate_ResolvesWeekdayToNextOccurrence()
    {
        //Act
        var result = DateResolver.ResolveRelativeDate("monday");

        //Assert
        Assert.Equal(DayOfWeek.Monday, result!.Value.DayOfWeek);
        Assert.True(result.Value.Date > DateTime.UtcNow.Date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("before christmas")]
    [InlineData("next week")]
    public void ResolveRelativeDate_ReturnsNullForUnresolvablePhrases(string date)
    {
        //Act
        var result = DateResolver.ResolveRelativeDate(date);

        //Assert
        Assert.Null(result);
    }
}
