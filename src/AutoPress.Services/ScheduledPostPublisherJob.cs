using AutoPress.Models.Posts;
using AutoPress.Storage;
using JustScheduler;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoPress.Services;

public sealed class ScheduledPostPublisherJob(
    AppDbContext db,
    ILogger<ScheduledPostPublisherJob> logger) : IJob
{
    private static readonly HashSet<string> PromptInputStatusesToPublish = new(StringComparer.OrdinalIgnoreCase)
    {
        "Future",
        "Scheduled",
        "Ready",
        "Generated"
    };

    public async Task Run(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var posts = await db.Posts
            .Where(post => post.PostType == "post")
            .Where(post => post.Status == PostStatus.Scheduled)
            .Where(post => post.PublishedAt != null && post.PublishedAt <= now)
            .ToListAsync(cancellationToken);

        if (posts.Count == 0)
        {
            logger.LogDebug("No due scheduled posts found.");
            return;
        }

        foreach (var post in posts)
        {
            post.Status = PostStatus.Published;
            post.UpdatedAt = now;
        }

        var postIds = posts.Select(post => post.Id).ToList();
        var promptInputIds = await db.PromptPosts
            .Where(promptPost => promptPost.PostId != null && postIds.Contains(promptPost.PostId.Value))
            .Select(promptPost => promptPost.PromptInputId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (promptInputIds.Count > 0)
        {
            var promptInputs = await db.PromptInputs
                .Where(promptInput => promptInputIds.Contains(promptInput.Id))
                .ToListAsync(cancellationToken);

            foreach (var promptInput in promptInputs)
            {
                if (!PromptInputStatusesToPublish.Contains(promptInput.Status))
                {
                    continue;
                }

                promptInput.Status = "Published";
                promptInput.UpdatedAt = now;
            }

            await db.PromptPosts
                .Where(promptPost => promptPost.PostId != null && postIds.Contains(promptPost.PostId.Value))
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(promptPost => promptPost.PublishedAt, now)
                    .SetProperty(promptPost => promptPost.PublishResult, "Published by scheduled post job.")
                    .SetProperty(promptPost => promptPost.UpdatedAt, now), cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Published {PostCount} scheduled post(s).", posts.Count);
    }
}
