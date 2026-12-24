using WhoOrderWhat.Shared.Time;

namespace WhoOrderWhat.WebApi.Infrastructure;

/// <summary>Uses the time zone the browser sends (e.g. "Asia/Kuala_Lumpur"), or UTC without one.</summary>
public class VisitorClock : IVisitorClock
{
    private readonly TimeZoneInfo _timeZone;

    public VisitorClock(IHttpContextAccessor httpContextAccessor)
    {
        string? id = httpContextAccessor.HttpContext?.Request.Headers["X-Time-Zone"];
        _timeZone = id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Utc;
    }

    public DateTime Today => ToLocal(DateTime.UtcNow).Date;

    public DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc.AsUtc(), _timeZone);
}
