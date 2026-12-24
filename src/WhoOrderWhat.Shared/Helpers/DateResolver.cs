using System.Globalization;

namespace WhoOrderWhat.Shared.Helpers;

public static class DateResolver
{
    // Customers write day-first dates ("5/7/2026" = 5 July), so slash dates must not be
    // parsed with the invariant culture, which reads them month-first as May 7.
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    private static readonly string[] FullDateFormats =
    [
        "yyyy-MM-dd", "yyyy/MM/dd",
        "d/M/yyyy", "d-M-yyyy",
        "d MMMM yyyy", "MMMM d yyyy", "d MMM yyyy", "MMM d yyyy"
    ];

    // Tried before general parsing: a bare "June 20" would otherwise be read by en-GB
    // as month + year (June 2020) instead of month + day.
    private static readonly string[] YearlessFormats = ["d MMMM", "MMMM d", "d MMM", "MMM d"];

    /// <summary>
    /// Resolves a date phrase against the customer's <paramref name="today"/>. The result has no
    /// time zone: it is a calendar day, so it must not shift when a browser converts it.
    /// </summary>
    public static DateTime? ResolveRelativeDate(string date, DateTime? today = null)
    {
        if (string.IsNullOrWhiteSpace(date))
            return null;

        date = date.Trim();
        var from = DateTime.SpecifyKind((today ?? DateTime.UtcNow).Date, DateTimeKind.Unspecified);

        if (DateTime.TryParseExact(date, FullDateFormats, Culture, DateTimeStyles.None, out var fullDate))
            return fullDate;

        // Read against a leap year so "29 February" parses.
        if (YearlessFormats.Any(format =>
                DateTime.TryParseExact($"{date} 2000", $"{format} yyyy", Culture, DateTimeStyles.None, out fullDate)))
            return NextOccurrence(fullDate.Month, fullDate.Day, from);

        switch (date.ToLowerInvariant())
        {
            case "day after tomorrow":
                return from.AddDays(2);
            case "tomorrow":
                return from.AddDays(1);
            case "today":
                return from;
        }

        if (char.IsLetter(date[0]) && Enum.TryParse<DayOfWeek>(date, true, out var day))
        {
            var diff = ((int)day - (int)from.DayOfWeek + 7) % 7;
            return from.AddDays(diff == 0 ? 7 : diff);
        }

        return DateTime.TryParse(date, Culture, DateTimeStyles.None, out var parsed)
            ? DateTime.SpecifyKind(parsed.Date, DateTimeKind.Unspecified)
            : null;
    }

    // An order in December for "5 January" means next month, not eleven months ago.
    private static DateTime NextOccurrence(int month, int day, DateTime from)
    {
        var year = from.Year;
        while (day > DateTime.DaysInMonth(year, month) || new DateTime(year, month, day) < from)
        {
            year++;
        }

        return new DateTime(year, month, day);
    }
}
