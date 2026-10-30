namespace CoWorkingHub.Services.Subscriptions;

// Package hours renew every subscription month, counted from the start date
public static class SubscriptionMonth
{
    // First day of the month that contains the day, and the first day of the next one
    public static (DateOnly Start, DateOnly End) Get(DateOnly startDate, DateOnly day)
    {
        var months = (day.Year - startDate.Year) * 12 + day.Month - startDate.Month;
        if (startDate.AddMonths(months) > day)
        {
            months--;
        }

        months = Math.Max(months, 0);
        return (startDate.AddMonths(months), startDate.AddMonths(months + 1));
    }
}
