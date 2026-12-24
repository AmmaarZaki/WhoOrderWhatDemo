namespace WhoOrderWhat.Shared.Time;

/// <summary>Dates as the visitor sees them, so "tomorrow" and "9 am" mean their tomorrow and their 9 am.</summary>
public interface IVisitorClock
{
    DateTime Today { get; }
    DateTime ToLocal(DateTime utc);
}
