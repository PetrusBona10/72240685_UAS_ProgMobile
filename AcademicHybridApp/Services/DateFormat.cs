using System.Globalization;

namespace AcademicHybridApp.Services;

public static class DateFormat
{
    private static readonly CultureInfo _indonesianCulture = CultureInfo.GetCultureInfo("id-ID");

    public static string WeekdayMonthDay(DateOnly date) => FormatIndonesianDate(date, "dddd, d MMMM");

    public static string WeekdayMonthDayYear(DateOnly date) => FormatIndonesianDate(date, "dddd, d MMMM yyyy");

    public static string WeekdayShortMonthDayYear(DateOnly date) => FormatIndonesianDate(date, "dddd, d MMM yyyy");

    public static string LocalShortDate(DateOnly date) => date.ToDateTime(TimeOnly.MinValue).ToString("dd MMM yyyy", CultureInfo.CurrentCulture);

    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.CurrentCulture);

    public static string CheckInWib(DateTime value)
    {
        var utc = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return $"{utc.AddHours(7).ToString("dd MMM yyyy HH:mm", CultureInfo.CurrentCulture)} WIB";
    }

    private static string FormatIndonesianDate(DateOnly date, string format) =>
        date.ToDateTime(TimeOnly.MinValue).ToString(format, _indonesianCulture);
}
