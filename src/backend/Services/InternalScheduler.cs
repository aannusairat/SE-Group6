using Microsoft.Extensions.Options;

namespace Mms.Api.Services;

// Triggers one simulation cycle per interval, independently of user requests. Cycles never overlap.
public sealed class InternalScheduler(IServiceScopeFactory scopes, IOptions<MonitoringOptions> options, TimeProvider clock,
    ILogger<InternalScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.Value.IntervalSeconds == 0)
        {
            logger.LogInformation("The sensor simulation is turned off.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalSeconds), clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await TriggerCycleAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // A normal shutdown.
        }
    }

    // A failed cycle must not stop the application or the next cycle. A database error during shutdown ends here too.
    private async Task TriggerCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SensorWorker>().RunCycleAsync(cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(error, "The sensor simulation cycle failed. The next cycle will try again.");
        }
    }
}
