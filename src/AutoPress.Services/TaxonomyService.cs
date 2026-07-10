using AutoPress.Models.Taxonomy;
using AutoPress.Query.Projections;
using AutoPress.Storage;
using Microsoft.EntityFrameworkCore;

namespace AutoPress.Services;

public sealed class TaxonomyService(AppDbContext db)
{
    public Task<List<CategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default)
        => db.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToCategoryDtos()
            .ToListAsync(cancellationToken);

    public Task<List<TagDto>> ListTagsAsync(CancellationToken cancellationToken = default)
        => db.Tags
            .AsNoTracking()
            .OrderBy(tag => tag.Name)
            .ToTagDtos()
            .ToListAsync(cancellationToken);
}
