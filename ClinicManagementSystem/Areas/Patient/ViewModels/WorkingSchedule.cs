using System.Globalization;
using System.Text.RegularExpressions;

namespace ClinicManagementSystem.Areas.PatientPortal.ViewModels;

// WorkingHours is free text. Only accept complete, unambiguous schedules.
public sealed record WorkingSchedule(int[] Days, int StartMinute, int EndMinute)
{
    private const string Day = @"[a-zA-Z]{3,9}";
    private const string Clock = @"[0-9]{1,2}(?::[0-9]{2})?\s*(?:AM|PM)?";
    private static readonly Regex Pattern = new(
        $@"^(?:(?<first>{Day})(?:\s*-\s*(?<last>{Day}))?(?:\s*[,·:]\s*|\s+))?" +
        $@"(?<start>{Clock})\s*-\s*(?<end>{Clock})$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static WorkingSchedule? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var match = Pattern.Match(text.Trim().Replace('–', '-').Replace('—', '-'));
        if (!match.Success) return null;

        var start = match.Groups["start"].Value.Trim();
        var end = match.Groups["end"].Value.Trim();
        bool twelveHour = char.IsLetter(start[^1]);
        if (twelveHour != char.IsLetter(end[^1])) return null;
        string[] formats = twelveHour ? ["htt", "h:mmtt"] : ["H:mm"];
        if (!TimeOnly.TryParseExact(start.Replace(" ", ""), formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var from) ||
            !TimeOnly.TryParseExact(end.Replace(" ", ""), formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var until) || from >= until)
            return null;

        int[] days = [0, 1, 2, 3, 4, 5, 6];
        if (match.Groups["first"].Success)
        {
            int first = DayIndex(match.Groups["first"].Value);
            int last = match.Groups["last"].Success ? DayIndex(match.Groups["last"].Value) : first;
            if (first < 0 || last < 0) return null;
            days = Enumerable.Range(0, (last - first + 7) % 7 + 1)
                .Select(offset => (first + offset) % 7).ToArray();
        }

        return new(days, from.Hour * 60 + from.Minute, until.Hour * 60 + until.Minute);
    }

    private static int DayIndex(string day)
    {
        var names = CultureInfo.InvariantCulture.DateTimeFormat;
        return Array.FindIndex(names.DayNames, name => name.Equals(day, StringComparison.OrdinalIgnoreCase)
            || name[..3].Equals(day, StringComparison.OrdinalIgnoreCase));
    }

    public bool Allows(DateTime date)
    {
        int minute = date.Hour * 60 + date.Minute;
        return Days.Contains((int)date.DayOfWeek) && minute >= StartMinute && minute < EndMinute;
    }
}
