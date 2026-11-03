namespace CoWorkingHub.Services.Subscriptions;

// Every hour: runs the subscription renewal steps
public class SubscriptionRenewalWorker(IServiceScopeFactory scopeFactory, ILogger<SubscriptionRenewalWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var renewalService = scope.ServiceProvider.GetRequiredService<ISubscriptionRenewalService>();
                await renewalService.RunAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Subscription renewal failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
