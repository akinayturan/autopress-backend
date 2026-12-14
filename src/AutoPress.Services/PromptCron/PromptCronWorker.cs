using System.Text.Json;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AutoPress.Services.PromptCron;

public sealed class PromptCronWorker(
    IServiceScopeFactory scopeFactory, IOptions<PromptCronOptions> options, ILogger<PromptCronWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Ready) return;

        using var clock = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await clock.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessNextAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning("Prompt Cron could not poll or update its queue ({ErrorType}).", exception.GetType().Name);
            }
        }
    }

    private async Task ProcessNextAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        var available = db.PromptCronRuns.Where(run => (run.Status == "Queued" && run.AvailableAt <= now)
            || (run.Status == "Running" && run.LeaseUntil <= now));
        var next = await available.AsNoTracking().OrderBy(run => run.AvailableAt).ThenBy(run => run.CreatedAt)
            .Select(run => new { run.Id, run.Attempts }).FirstOrDefaultAsync(stoppingToken);
        if (next is null) return;

        if (next.Attempts >= PromptCronQueue.MaxAttempts)
        {
            await available.Where(run => run.Id == next.Id && run.Attempts >= PromptCronQueue.MaxAttempts)
                .ExecuteUpdateAsync(set => set.SetProperty(run => run.Status, "Failed")
                    .SetProperty(run => run.Error, "The previous worker did not finish. Retry to resume.")
                    .SetProperty(run => run.LeaseId, (Guid?)null).SetProperty(run => run.LeaseUntil, (DateTimeOffset?)null)
                    .SetProperty(run => run.UpdatedAt, now), stoppingToken);
            return;
        }

        var lease = Guid.NewGuid();
        var claimed = await available.Where(run => run.Id == next.Id && run.Attempts == next.Attempts)
            .ExecuteUpdateAsync(set => set.SetProperty(run => run.Status, "Running")
                .SetProperty(run => run.LeaseId, lease).SetProperty(run => run.LeaseUntil, now.AddMinutes(18))
                .SetProperty(run => run.Error, (string?)null).SetProperty(run => run.UpdatedAt, now)
                .SetProperty(run => run.Attempts, run => run.Attempts + 1), stoppingToken);
        if (claimed != 1) return;

        var item = await db.PromptCronRuns.SingleAsync(run => run.Id == next.Id && run.LeaseId == lease, stoppingToken);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        budget.CancelAfter(TimeSpan.FromMinutes(16));
        try
        {
            await scope.ServiceProvider.GetRequiredService<PromptCronProcessor>().RunAsync(item, budget.Token);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            using var save = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await ReleaseAsync(item.Id, lease, "Worker stopped. The job will resume.", true, TimeSpan.Zero, save.Token);
        }
        catch (Exception exception)
        {
            var provider = exception as PromptCronProviderException;
            var retryable = provider?.Retryable ?? exception is HttpRequestException or OperationCanceledException or JsonException or FormatException
                || exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure };
            var message = provider?.Message ?? (exception is OperationCanceledException
                ? "The current stage timed out." : "The current stage failed. See the server log.");
            var retry = retryable && item.Attempts < PromptCronQueue.MaxAttempts;
            var delay = provider?.RetryAfter is { } after && after > TimeSpan.Zero
                ? after : TimeSpan.FromSeconds(30 * item.Attempts);
            logger.LogWarning("Prompt Cron run {RunId} failed at {Stage} ({ErrorType}). {Message}",
                item.Id, item.Stage, exception.GetType().Name, message);
            await ReleaseAsync(item.Id, lease, message, retry, delay, stoppingToken);
        }
    }

    private async Task ReleaseAsync(Guid id, Guid lease, string error, bool retry, TimeSpan delay, CancellationToken token)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        await db.PromptCronRuns.Where(run => run.Id == id && run.LeaseId == lease)
            .ExecuteUpdateAsync(set => set.SetProperty(run => run.Status, retry ? "Queued" : "Failed")
                .SetProperty(run => run.Error, error).SetProperty(run => run.UpdatedAt, now)
                .SetProperty(run => run.AvailableAt, now + delay)
                .SetProperty(run => run.LeaseId, (Guid?)null).SetProperty(run => run.LeaseUntil, (DateTimeOffset?)null), token);
    }
}
