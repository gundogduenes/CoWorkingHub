namespace CoWorkingHub.Services.CheckIns;

// Every 10 minutes: checks out people whose booking ended or whose venue closed
public class CheckOutWorker(IServiceScopeFactory scopeFactory, ILogger<CheckOutWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var checkInService = scope.ServiceProvider.GetRequiredService<ICheckInService>();
                await checkInService.AutoCheckOutAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Auto check-out failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
