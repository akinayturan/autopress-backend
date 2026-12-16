using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    /// <summary>
    /// True when the request carries an authenticated Admin principal.
    /// Anonymous callers of AllowAnonymous endpoints only ever see public (published) content.
    /// </summary>
    public static bool IsAdminRequest(this ControllerBase controller)
        => controller.User.Identity?.IsAuthenticated == true && controller.User.IsInRole("Admin");

    public static async Task<Pagination<T>> Paginate<T>(
        this ControllerBase controller,
        IQueryable<T> source,
        bool orderSupported = true,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, ReadInt(controller, "page", 1));
        var itemPerPage = ReadInt(controller, "itemPerPage", 15);
        if (itemPerPage == 0 || itemPerPage < -1)
        {
            itemPerPage = 15;
        }

        var items = source;
        if (orderSupported && controller.Request.Query.TryGetValue("sort", out var sort))
        {
            var property = FindProperty(typeof(T), sort.ToString());
            if (property is not null)
            {
                var desc = !controller.Request.Query.TryGetValue("desc", out var descValue) ||
                           bool.TryParse(descValue.ToString(), out var parsedDesc) && parsedDesc;
                items = ApplyOrder(items, property, desc);
            }
        }

        var count = await items.CountAsync(cancellationToken);
        if (itemPerPage == -1)
        {
            return new Pagination<T>
            {
                currentPage = 1,
                pageCount = count == 0 ? 0 : 1,
                itemCount = count,
                data = await items.ToListAsync(cancellationToken)
            };
        }

        itemPerPage = Math.Min(itemPerPage, 200);
        var pageCount = count == 0 ? 0 : (int)Math.Ceiling(count / (decimal)itemPerPage);
        var currentPage = pageCount == 0 ? 1 : Math.Min(page, pageCount);
        return new Pagination<T>
        {
            currentPage = currentPage,
            pageCount = pageCount,
            itemCount = count,
            data = await items
                .Skip((currentPage - 1) * itemPerPage)
                .Take(itemPerPage)
                .ToListAsync(cancellationToken)
        };
    }

    public static Pagination<T> Paginate<T>(
        this ControllerBase controller,
        IEnumerable<T> source,
        bool orderSupported = true)
    {
        var page = ReadInt(controller, "page", 1);
        var itemPerPage = ReadInt(controller, "itemPerPage", 15);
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

    private static IQueryable<T> ApplyOrder<T>(IQueryable<T> source, PropertyInfo property, bool desc)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(T), "item");
        var body = System.Linq.Expressions.Expression.Property(parameter, property);
        var lambda = System.Linq.Expressions.Expression.Lambda(body, parameter);
        var method = desc ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy);
        var call = System.Linq.Expressions.Expression.Call(
            typeof(Queryable),
            method,
            [typeof(T), property.PropertyType],
            source.Expression,
            System.Linq.Expressions.Expression.Quote(lambda));
        return source.Provider.CreateQuery<T>(call);
    }
}
