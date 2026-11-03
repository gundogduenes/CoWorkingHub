namespace CoWorkingHub.Services.Subscriptions;

// Reminders, renewals, grace periods and scheduled starts
public interface ISubscriptionRenewalService
{
    Task RunAsync();
}
