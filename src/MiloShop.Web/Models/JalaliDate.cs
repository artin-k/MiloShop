using System.Globalization;

namespace MiloShop.Web.Models;

public static class JalaliDate
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");

    public static DateTime TehranTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran);

    public static string Format(DateTime date) =>
        date.ToString("yyyy/MM/dd", CultureInfo.GetCultureInfo("fa-IR"));

    public static string FormatUtc(DateTime utc) =>
        TehranTime(utc).ToString("yyyy/MM/dd HH:mm", CultureInfo.GetCultureInfo("fa-IR"));

    private static string Digits(string input) => string.Concat(input.Trim().Select(c =>
        char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c));

    public static bool TryDate(string? text, out DateTime date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = Digits(text).Split('/');
        if (parts.Length != 3 || parts[0].Length != 4 ||
            parts.Skip(1).Any(part => part.Length is < 1 or > 2) ||
            parts.Any(part => !part.All(char.IsAsciiDigit)) ||
            !int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var month) ||
            !int.TryParse(parts[2], out var day)) return false;
        try
        {
            date = new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static bool TryUtc(string? day, string? time, out DateTime utc)
    {
        utc = default;
        if (!TryDate(day, out var date) || string.IsNullOrWhiteSpace(time) ||
            !TimeOnly.TryParseExact(Digits(time), "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var clock)) return false;
        var local = date.Add(clock.ToTimeSpan());
        if (Tehran.IsInvalidTime(local)) return false;
        utc = TimeZoneInfo.ConvertTimeToUtc(local, Tehran);
        return true;
    }
}

public record JalaliField(string Name, string Label, string? Value);
