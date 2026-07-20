using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace AutoPress.Api.Server.Utils;

public sealed record Pagination<T>
{
    public int currentPage { get; init; }
    public int pageCount { get; init; }
    public int itemCount { get; init; }
    public IReadOnlyCollection<T> data { get; init; } = [];
}

public static class ControllerExtensions
{
    public static Pagination<T> Paginate<T>(
        this ControllerBase controller,
        IEnumerable<T> source,
        bool orderSupported = true)
    {
        var page = ReadInt(controller, "page", 1);
        var itemPerPage = ReadInt(controller, "itemPerPage", 20);
        var items = source;

        if (orderSupported && controller.Request.Query.TryGetValue("sort", out var sort))
        {
            var property = FindProperty(typeof(T), sort.ToString());
            if (property is not null)
            {
                var desc = !controller.Request.Query.TryGetValue("desc", out var descValue) ||
                           bool.TryParse(descValue.ToString(), out var parsedDesc) && parsedDesc;

                items = desc
                    ? items.OrderByDescending(item => property.GetValue(item))
                    : items.OrderBy(item => property.GetValue(item));
            }
        }

        var data = items.ToList();
        if (itemPerPage == -1)
        {
            return new Pagination<T>
            {
                currentPage = 1,
                pageCount = 1,
                itemCount = data.Count,
                data = data
            };
        }

        var count = data.Count;
        return new Pagination<T>
        {
            currentPage = page,
            pageCount = count == 0 ? 0 : (int)Math.Ceiling(count / (decimal)itemPerPage),
            itemCount = count,
            data = data
                .Skip((page - 1) * itemPerPage)
                .Take(itemPerPage)
                .ToList()
        };
    }

    private static int ReadInt(ControllerBase controller, string key, int fallback)
        => int.TryParse(controller.Request.Query[key], out var value) ? value : fallback;

    private static PropertyInfo? FindProperty(Type type, string name)
        => type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase));
}
