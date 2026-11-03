namespace CoWorkingHub.Services.Subscriptions;

// Package hours renew every subscription month, counted from the start date
public static class SubscriptionMonth
{
    // First day of the month that contains the day, and the first day of the next one
    public static (DateOnly Start, DateOnly End) Get(DateOnly startDate, DateOnly day)
    {
        var months = Index(startDate, day);
        return (startDate.AddMonths(months), startDate.AddMonths(months + 1));
    }

    // 0 for the first month, 1 for the second...
    public static int Index(DateOnly startDate, DateOnly day)
    {
        var months = (day.Year - startDate.Year) * 12 + day.Month - startDate.Month;
        if (startDate.AddMonths(months) > day)
        {
            months--;
        }

        return Math.Max(months, 0);
    }

    // Last day of the subscription; a 1-month package from 15.01 ends on 14.02
    public static DateOnly GetEndDate(DateOnly startDate, int months)
    {
        return startDate.AddMonths(months).AddDays(-1);
    }
}
