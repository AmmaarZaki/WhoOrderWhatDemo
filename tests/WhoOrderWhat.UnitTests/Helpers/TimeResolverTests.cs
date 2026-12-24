using WhoOrderWhat.Shared.Helpers;

namespace WhoOrderWhat.UnitTests.Helpers;

public class TimeResolverTests
{
    [Theory]
    [InlineData("9 am", 9, 0)]
    [InlineData("9am", 9, 0)]
    [InlineData("9 AM", 9, 0)]
    [InlineData("9:30 pm", 21, 30)]
    [InlineData("9.30pm", 21, 30)]
    [InlineData("12 pm", 12, 0)]
    [InlineData("12 am", 0, 0)]
    [InlineData("14:00", 14, 0)]
    public void ResolveTime_ParsesCommonTimePhrases(string time, int expectedHour, int expectedMinute)
    {
        //Act
        var result = TimeResolver.ResolveTime(time);

        //Assert
        Assert.Equal(new TimeSpan(expectedHour, expectedMinute, 0), result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("noon")]
    [InlineData("in the morning")]
    [InlineData("whenever works")]
    public void ResolveTime_ReturnsNullForUnparseablePhrases(string time)
    {
        //Act
        var result = TimeResolver.ResolveTime(time);

        //Assert
        Assert.Null(result);
    }
}
