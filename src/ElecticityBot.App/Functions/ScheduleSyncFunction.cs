using ElecticityBot.App.Services;
using Microsoft.Azure.Functions.Worker;

namespace ElecticityBot.App.Functions;

public class ScheduleSyncFunction(ScheduleSyncJob syncJob, ILogger<ScheduleSyncFunction> logger)
{
    [Function("ScheduleSync")]
    public async Task Run(
        [TimerTrigger("0 10 * * * *")] TimerInfo timerInfo,
        CancellationToken ct)
    {
        logger.LogInformation("Schedule sync triggered at {Time}", DateTime.UtcNow);
        await syncJob.SyncAsync(ct);
    }
}
