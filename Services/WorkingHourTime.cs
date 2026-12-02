namespace CoWorkingHub.Services;

// Working hours are whole hours. Closing at midnight (24:00) is stored as 23:59:59.
public static class WorkingHourTime
{
    public static readonly TimeOnly Midnight = new(23, 59, 59);

    // 24 -> 23:59:59
    public static TimeOnly ToTime(int hour) => hour == 24 ? Midnight : new TimeOnly(hour, 0);

    // 23:59:59 -> 24
    public static int ToHour(TimeOnly time) => time == Midnight ? 24 : time.Hour;

    // "09:00", midnight close as "24:00"
    public static string Text(TimeOnly time) => time == Midnight ? "24:00" : time.ToString("HH:mm");
}
