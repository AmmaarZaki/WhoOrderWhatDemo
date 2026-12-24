using System.Globalization;
using System.Text.RegularExpressions;

namespace WhoOrderWhat.Shared.Helpers;

public static class TimeResolver
{
    public static TimeSpan? ResolveTime(string time)
    {
        if (string.IsNullOrWhiteSpace(time))
            return null;

        // Normalize "9am" / "9.30pm" style phrases to something the invariant culture parses.
        time = time.Trim().ToLowerInvariant();
        time = time.Replace('.', ':');
        time = Regex.Replace(time, @"(\d)\s*(am|pm)$", "$1 $2");

        if (DateTime.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return parsed.TimeOfDay;

        return null;
    }
}
