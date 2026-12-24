namespace WhoOrderWhat.Shared.Time;

public static class DateTimeExtensions
{
    /// <summary>PostgreSQL only accepts UTC timestamps; a value sent without an offset is taken as UTC.</summary>
    public static DateTime AsUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
