using WhoOrderWhat.Shared.Time;

namespace WhoOrderWhat.UnitTests.Common;

public sealed class TestVisitorClock : IVisitorClock
{
    public DateTime Today { get; set; } = new(2026, 12, 23);
    public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;
    public DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc.AsUtc(), TimeZone);
}
