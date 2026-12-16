using System.ComponentModel.DataAnnotations;
using AutoPress.Api.Server.Utils;
using AutoPress.Models.Comments;
using AutoPress.Storage;
using AutoPress.Storage.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Api.Server.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/comments")]
public sealed class CommentsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<Pagination<AdminCommentDto>> List(
        [FromQuery] long? websiteId,
        [FromQuery] CommentStatus? status,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        var comments = db.Comments.AsNoTracking();
        if (websiteId is not null)
            comments = comments.Where(comment => comment.WebsiteId == websiteId);
        comments = status is { } selected
            ? comments.Where(comment => comment.Status == selected)
            : comments.Where(comment => comment.Status != CommentStatus.Trash);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            comments = comments.Where(comment => comment.AuthorName.ToLower().Contains(term)
                || comment.Content.ToLower().Contains(term)
                || comment.Post.Slug.ToLower().Contains(term));
        }

        return this.Paginate(Project(comments.OrderByDescending(comment => comment.Id)), cancellationToken: cancellationToken);
    }

    [HttpGet("posts")]
    public Task<Pagination<CommentPostOption>> Posts(
        [FromQuery, Range(1, long.MaxValue)] long websiteId,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        var posts = db.Posts.AsNoTracking().Where(post =>
            post.WebsiteId == websiteId && post.Website.IsActive && post.PostType == "post");
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLowerInvariant();
            posts = posts.Where(post => post.Slug.ToLower().Contains(term)
                || (post.TitleTr != null && post.TitleTr.ToLower().Contains(term))
                || (post.TitleEn != null && post.TitleEn.ToLower().Contains(term))
                || (post.TitlePt != null && post.TitlePt.ToLower().Contains(term)));
        }

        return this.Paginate(posts.OrderByDescending(post => post.Id)
            .Select(post => new CommentPostOption(post.Id, post.TitleTr ?? post.TitleEn ?? post.TitlePt ?? post.Slug)),
            cancellationToken: cancellationToken);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AdminCommentDto>> Get(long id, CancellationToken cancellationToken)
    {
        var comment = await FindDtoAsync(id, cancellationToken);
        return comment is null ? NotFound() : Ok(comment);
    }

    [HttpPut]
    [HttpPost]
    public async Task<ActionResult<AdminCommentDto>> Create(CreateCommentRequest request, CancellationToken cancellationToken)
    {
        var postExists = await db.Posts.AnyAsync(post => post.Id == request.PostId
            && post.WebsiteId == request.WebsiteId && post.Website.IsActive && post.PostType == "post", cancellationToken);
        if (!postExists)
            return BadRequest(new { message = "Choose a post from the selected website." });

        var comment = new CommentEntity
        {
            WebsiteId = request.WebsiteId,
            PostId = request.PostId,
            AuthorName = request.AuthorName.Trim(),
            Content = request.Content.Trim(),
            Status = request.Status,
            CommentType = "comment",
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Comments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = comment.Id }, await FindDtoAsync(comment.Id, cancellationToken));
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    public async Task<ActionResult<AdminCommentDto>> Update(long id, EditCommentRequest request, CancellationToken cancellationToken)
    {
        var comment = await db.Comments.FindAsync([id], cancellationToken);
        if (comment is null)
            return NotFound();

        comment.AuthorName = request.AuthorName.Trim();
        comment.Content = request.Content.Trim();
        comment.Status = request.Status;
        comment.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await FindDtoAsync(id, cancellationToken));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Trash(long id, CancellationToken cancellationToken)
    {
        var comment = await db.Comments.FindAsync([id], cancellationToken);
        if (comment is null)
            return NotFound();

        if (comment.Status != CommentStatus.Trash)
        {
            comment.Status = CommentStatus.Trash;
            comment.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        return NoContent();
    }

    private Task<AdminCommentDto?> FindDtoAsync(long id, CancellationToken cancellationToken)
        => Project(db.Comments.AsNoTracking().Where(comment => comment.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    private static IQueryable<AdminCommentDto> Project(IQueryable<CommentEntity> comments) =>
        comments.Select(comment => new AdminCommentDto(
            comment.Id, comment.WebsiteId, comment.Website.Name, comment.PostId,
            comment.Post.TitleTr ?? comment.Post.TitleEn ?? comment.Post.TitlePt ?? comment.Post.Slug,
            comment.ParentCommentId, comment.AuthorName, comment.Content,
            comment.Status, comment.CommentType, comment.CreatedAt));
}

public sealed record AdminCommentDto(
    long Id, long WebsiteId, string WebsiteName, long PostId, string PostTitle,
    long? ParentCommentId, string AuthorName, string Content, CommentStatus Status,
    string CommentType, DateTimeOffset CreatedAt);

public sealed record CommentPostOption(long Id, string Name);

public class EditCommentRequest
{
    [Required, StringLength(255)]
    public required string AuthorName { get; init; }

    [Required]
    public required string Content { get; init; }

    [EnumDataType(typeof(CommentStatus))]
    public CommentStatus Status { get; init; }
}

public sealed class CreateCommentRequest : EditCommentRequest
{
    [Range(1, long.MaxValue)]
    public long WebsiteId { get; init; }

    [Range(1, long.MaxValue)]
    public long PostId { get; init; }
}
