using AutoPress.Models.Posts;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AutoPress.Services.PromptCron;

public sealed record PromptCronCandidate(long PromptInputId, DateOnly PromptDate, int PromptOrder, string? TopicTitle);
public sealed record PromptCronRunView(Guid Id, long PromptInputId, DateOnly PromptDate, string Status, string Stage,
    int Attempts, DateTimeOffset UpdatedAt, DateTimeOffset AvailableAt, string? Error, long? PostId, string? PostUrl);
public sealed record PromptCronOverview(bool Enabled, PromptCronCandidate? Next, PromptCronRunView? Current, bool IncludeFuture = false);
public sealed class PromptCronConflict(string message) : Exception(message);

public sealed class PromptCronQueue(AppDbContext db, WebsiteService websites, IOptions<PromptCronOptions> options)
{
    internal static readonly TimeZoneInfo PublishingZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    internal const int MaxAttempts = 3;
    internal const int MaxArticlesPerDay = 5;

    public async Task<PromptCronOverview> GetOverviewAsync(CancellationToken token, bool includeFuture = false)
    {
        var site = await websites.ResolveIdAsync(null, token);
        includeFuture = includeFuture && site == await websites.ResolveActiveIdByKeyAsync("eskipano", token);
        var runs = db.PromptCronRuns.AsNoTracking().Where(run => run.WebsiteId == site);
        var current = await runs.OrderByDescending(run => run.Status == "Queued" || run.Status == "Running")
            .ThenByDescending(run => run.UpdatedAt).Select(View).FirstOrDefaultAsync(token);
        var next = await FindNextAsync(site, DateTimeOffset.UtcNow, token, includeFuture);
        return new PromptCronOverview(options.Value.Ready, next, current, includeFuture);
    }

    public async Task<PromptCronRunView?> GetAsync(Guid id, CancellationToken token)
    {
        var site = await websites.ResolveIdAsync(null, token);
        return await db.PromptCronRuns.AsNoTracking().Where(run => run.WebsiteId == site && run.Id == id)
            .Select(View).SingleOrDefaultAsync(token);
    }

    public async Task<PromptCronRunView> StartAsync(long promptInputId, CancellationToken token, bool includeFuture = false)
    {
        EnsureEnabled();
        var site = await websites.ResolveIdAsync(null, token);
        if (includeFuture && site != await websites.ResolveActiveIdByKeyAsync("eskipano", token))
            throw new PromptCronConflict("Future backfill is available only for Eski Pano.");
        var existing = await FindRunForPromptAsync(site, promptInputId, token);
        if (existing is not null) return existing;

        var now = DateTimeOffset.UtcNow;
        var candidate = await FindNextAsync(site, now, token, includeFuture);
        if (candidate?.PromptInputId != promptInputId)
            throw new PromptCronConflict("The next prompt changed. Refresh the preview.");

        var run = new PromptCronRunEntity
        {
            Id = Guid.NewGuid(), WebsiteId = site, PromptInputId = promptInputId,
            PromptDate = candidate.PromptDate, CreatedAt = now, UpdatedAt = now, AvailableAt = now
        };
        db.PromptCronRuns.Add(run);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(run).State = EntityState.Detached;
            return await FindRunForPromptAsync(site, promptInputId, token)
                ?? throw new PromptCronConflict("An article is already queued for this website.");
        }
        return await db.PromptCronRuns.AsNoTracking().Where(item => item.Id == run.Id).Select(View).SingleAsync(token);
    }

    public async Task<PromptCronRunView?> RetryAsync(Guid id, CancellationToken token)
    {
        EnsureEnabled();
        var site = await websites.ResolveIdAsync(null, token);
        var now = DateTimeOffset.UtcNow;
        try
        {
            await db.PromptCronRuns.Where(run => run.WebsiteId == site && run.Id == id && run.Status == "Failed")
                .ExecuteUpdateAsync(set => set.SetProperty(run => run.Status, "Queued")
                    .SetProperty(run => run.Attempts, 0).SetProperty(run => run.Error, (string?)null)
                    .SetProperty(run => run.LeaseId, (Guid?)null).SetProperty(run => run.LeaseUntil, (DateTimeOffset?)null)
                    .SetProperty(run => run.UpdatedAt, now).SetProperty(run => run.AvailableAt, now), token);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new PromptCronConflict("An article is already queued for this website.");
        }

        var run = await GetAsync(id, token);
        if (run is not null && run.Status is not ("Queued" or "Running"))
            throw new PromptCronConflict("Only a failed run can be retried.");
        return run;
    }

    internal async Task<PromptCronCandidate?> FindNextAsync(long site, DateTimeOffset now, CancellationToken token, bool includeFuture = false)
    {
        var start = options.Value.StartDate;
        var local = TimeZoneInfo.ConvertTime(now, PublishingZone);
        var today = DateOnly.FromDateTime(local.DateTime);
        var time = TimeOnly.FromDateTime(local.DateTime);
        var (first, _) = Bounds(start);

        var dates = await db.Posts.AsNoTracking().Where(post => post.WebsiteId == site && post.PostType == "post"
                && post.PublishedAt >= first
                && (post.Status == PostStatus.Published || post.Status == PostStatus.Scheduled))
            .Select(post => post.PublishedAt!.Value).ToListAsync(token);
        var counts = dates
            .GroupBy(value => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, PublishingZone).DateTime))
            .ToDictionary(group => group.Key, group => group.Count());
        var candidates = await db.PromptInputs.AsNoTracking()
            .Where(input => input.WebsiteId == site && input.Status == "Planned" && input.PromptDate >= start
                && (input.PromptPost == null || input.PromptPost.PostId == null))
            .Select(input => new
            {
                Input = input,
                Due = input.PromptDate <= today && (input.ScheduledAt != null
                    ? input.ScheduledAt <= now
                    : input.PromptDate < today || input.PromptTime == null || input.PromptTime <= time)
            })
            .Where(item => includeFuture || item.Due)
            .OrderByDescending(item => item.Due).ThenBy(item => item.Input.PromptDate)
            .ThenBy(item => item.Input.PromptOrder).ThenBy(item => item.Input.Id)
            .Select(item => new PromptCronCandidate(item.Input.Id, item.Input.PromptDate, item.Input.PromptOrder, item.Input.TopicTitle))
            .ToListAsync(token);
        return candidates.FirstOrDefault(candidate => counts.GetValueOrDefault(candidate.PromptDate) < MaxArticlesPerDay);
    }

    internal static (DateTimeOffset Start, DateTimeOffset End) Bounds(DateOnly date)
        => (ToUtc(date, TimeOnly.MinValue), ToUtc(date.AddDays(1), TimeOnly.MinValue));

    internal static DateTimeOffset ToUtc(DateOnly date, TimeOnly time)
        => new(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), PublishingZone), TimeSpan.Zero);

    private Task<PromptCronRunView?> FindRunForPromptAsync(long site, long prompt, CancellationToken token)
        => db.PromptCronRuns.AsNoTracking().Where(run => run.WebsiteId == site && run.PromptInputId == prompt)
            .Select(View).SingleOrDefaultAsync(token);

    private void EnsureEnabled()
    {
        if (!options.Value.Ready) throw new PromptCronConflict("Prompt Cron is disabled or provider settings are missing.");
    }

    private static readonly System.Linq.Expressions.Expression<Func<PromptCronRunEntity, PromptCronRunView>> View =
        run => new PromptCronRunView(run.Id, run.PromptInputId, run.PromptDate, run.Status, run.Stage,
            run.Attempts, run.UpdatedAt, run.AvailableAt, run.Error, run.PostId, run.PostUrl);
}
