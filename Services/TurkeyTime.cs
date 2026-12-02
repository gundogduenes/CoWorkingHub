namespace CoWorkingHub.Services;

// All venues are in Türkiye; times are saved in UTC and shown in Türkiye time.
public static class TurkeyTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static DateTime Now => ToLocal(DateTime.UtcNow);

    public static DateOnly Today => DateOnly.FromDateTime(Now);

    public static DateTime ToLocal(DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    }

    // A whole hour of a local day; hour 24 is midnight of the next day
    public static DateTime ToUtc(DateOnly date, int hour)
    {
        var local = date.ToDateTime(TimeOnly.MinValue).AddHours(hour);
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);
    }

    public static DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time);
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);
    }

    // UTC range of a whole local day: local midnight to the next midnight
    public static (DateTime Start, DateTime End) DayRange(DateOnly day)
    {
        return DayRange(day, day);
    }

    // UTC range from local midnight of the first day to the end of the last day
    public static (DateTime Start, DateTime End) DayRange(DateOnly from, DateOnly to)
    {
        return (ToUtc(from, 0), ToUtc(to, 24));
    }

    // First day of the month that contains the date
    public static DateOnly StartOfMonth(DateOnly date)
    {
        return new DateOnly(date.Year, date.Month, 1);
    }

    // Last moment (UTC) a booking can be cancelled for a full refund
    public static DateTime FreeCancellationDeadline(DateTime bookingStartUtc, int freeCancellationHours)
    {
        return bookingStartUtc.AddHours(-freeCancellationHours);
    }

    // True while the booking can still be cancelled for a full refund
    public static bool IsWithinCancellationWindow(DateTime bookingStartUtc, int freeCancellationHours)
    {
        return DateTime.UtcNow <= FreeCancellationDeadline(bookingStartUtc, freeCancellationHours);
    }
}
