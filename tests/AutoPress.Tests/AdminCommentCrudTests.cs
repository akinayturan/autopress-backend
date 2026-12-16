using AutoPress.Api.Server.Controllers;
using AutoPress.Models.Comments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AutoPress.Tests;

public sealed class AdminCommentCrudTests
{
    [Fact]
    public async Task CreateModerateAndTrashPreservesPostScopeAndRecord()
    {
        await using var db = TestData.CreateDb();
        var site = TestData.AddWebsite(db, "bilgiotu");
        var other = TestData.AddWebsite(db, "eskipano", isDefault: true);
        var post = TestData.AddPost(db, site.Id, "article");
        var controller = new CommentsController(db);
        TestData.AttachContext(controller, TestData.AdminPrincipal());

        var wrongSite = await controller.Create(new CreateCommentRequest
        {
            WebsiteId = other.Id,
            PostId = post.Id,
            AuthorName = "Author",
            Content = "Body"
        }, default);
        Assert.IsType<BadRequestObjectResult>(wrongSite.Result);

        var created = await controller.Create(new CreateCommentRequest
        {
            WebsiteId = site.Id,
            PostId = post.Id,
            AuthorName = "Author",
            Content = "Body"
        }, default);
        var dto = Assert.IsType<AdminCommentDto>(Assert.IsType<CreatedAtActionResult>(created.Result).Value);
        Assert.Equal(CommentStatus.Pending, dto.Status);
        Assert.Equal(1, (await controller.List(site.Id, null, "Body", default)).itemCount);
        Assert.Equal(0, (await controller.List(other.Id, null, null, default)).itemCount);

        await controller.Update(dto.Id, new EditCommentRequest
        {
            AuthorName = "Author",
            Content = "Approved body",
            Status = CommentStatus.Approved
        }, default);
        Assert.Equal(1, (await controller.List(site.Id, CommentStatus.Approved, null, default)).itemCount);

        Assert.IsType<NoContentResult>(await controller.Trash(dto.Id, default));
        Assert.Equal(0, (await controller.List(site.Id, null, null, default)).itemCount);
        Assert.Equal(1, (await controller.List(site.Id, CommentStatus.Trash, null, default)).itemCount);
        Assert.Equal(post.Id, (await db.Comments.SingleAsync()).PostId);
    }
}
