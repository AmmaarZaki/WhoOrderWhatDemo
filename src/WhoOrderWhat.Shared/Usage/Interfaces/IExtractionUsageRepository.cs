namespace WhoOrderWhat.Shared.Usage.Interfaces;

public interface IExtractionUsageRepository
{
    /// <summary>
    /// Adds one to every counter, or to none of them. Returns the first limit that was already
    /// reached, or null when the extraction may go ahead.
    /// </summary>
    Task<UsageLimit?> TryReserve(DateOnly day, IReadOnlyList<UsageLimit> limits);

    Task<int> GetCount(DateOnly day, string scope);
    Task PurgeBefore(DateOnly day);
}
