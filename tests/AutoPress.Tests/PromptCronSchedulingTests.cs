using AutoPress.Models.Posts;
using AutoPress.Services;
using AutoPress.Services.PromptCron;
using AutoPress.Storage.Entities;
using Microsoft.Extensions.Options;
using Xunit;

namespace AutoPress.Tests;

public class PromptCronSchedulingTests
{
    [Fact]
    public async Task BackfillRespectsDuePriorityPortalBoundaryAndReservedDays()
    {
        using var db = TestData.CreateDb();
        var site = TestData.AddWebsite(db, "eskipano", isDefault: true);
        var queue = new PromptCronQueue(db, new WebsiteService(db), Options.Create(new PromptCronOptions
        {
            Enabled = true, StartDate = new(2020, 1, 1), EvrenApiKey = "test",
            CloudflareAccountId = "test", CloudflareApiToken = "test"
        }));
        var noon = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12));
        PromptInputEntity Add(int days, int order)
        {
            var at = noon.AddDays(days);
            var input = new PromptInputEntity
            {
                WebsiteId = site.Id, PromptOrder = order, TemplateFilePath = "test",
                PromptDate = DateOnly.FromDateTime(at.UtcDateTime), ScheduledAt = at, Status = "Planned"
            };
            db.PromptInputs.Add(input);
            db.SaveChanges();
            return input;
        }
        Add(2, 2);
        var future = Add(2, 1);
        Add(1, 1);
        for (var i = 0; i < 5; i++)
            TestData.AddPost(db, site.Id, $"reserved-{i}", PostStatus.Scheduled, noon.AddDays(1));
        var past = Add(-1, 1);
        Assert.Equal(past.Id, (await queue.GetOverviewAsync(default, true)).Next!.PromptInputId);
        past.Status = "Published";
        db.SaveChanges();
        Assert.Null((await queue.GetOverviewAsync(default)).Next);
        await Assert.ThrowsAsync<PromptCronConflict>(() => queue.StartAsync(future.Id, default));
        Assert.Equal(future.Id, (await queue.GetOverviewAsync(default, true)).Next!.PromptInputId);
        Assert.Equal(future.Id, (await queue.StartAsync(future.Id, default, true)).PromptInputId);
    }
}
