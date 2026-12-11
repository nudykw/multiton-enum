using System.Globalization;
using Gridify;
using MultitonEnums.Blazor.Samples.Contracts;
using MultitonEnums.Blazor.Samples.Data;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Query;

/// <summary>
/// Builds the Gridify mapper for one culture, so the same filter or ordering key resolves to the
/// localized text the user actually sees: a filter value typed as an English title matches only under
/// <c>en</c>, the Ukrainian title matches only under <c>uk</c>, and <c>orderBy=status</c> sorts by the
/// English or Ukrainian alphabet depending on the request.
/// </summary>
public sealed class TodoQueryService(InMemoryTodoStore store)
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    /// <summary>Runs filtering, ordering and paging for one request.</summary>
    public TodoTaskPageDto Query(
        string? culture,
        string? filter,
        string? orderBy,
        int page,
        int pageSize)
    {
        var resolvedCulture = Cultures.Resolve(culture);
        var effectivePage = Math.Max(page, 1);
        var effectivePageSize = Math.Clamp(pageSize <= 0 ? DefaultPageSize : pageSize, 1, MaxPageSize);
        var effectiveOrderBy = string.IsNullOrWhiteSpace(orderBy) ? "createdAt desc" : orderBy;
        var mapper = CreateMapper(resolvedCulture);

        // LINQ to Objects orders strings with the ambient culture, so the requested culture must be
        // current while the query runs; otherwise "orderBy=status" would use the server's culture.
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = resolvedCulture;

        try
        {
            var query = store.Query;

            if (!string.IsNullOrWhiteSpace(filter))
            {
                query = query.ApplyFiltering(filter, mapper);
            }

            var totalCount = query.Count();
            var items = query
                .ApplyOrdering(effectiveOrderBy, mapper)
                .ApplyPaging(effectivePage, effectivePageSize)
                .ToList()
                .Select(task => TodoTaskDto.From(task, resolvedCulture))
                .ToList();

            return new TodoTaskPageDto(items, totalCount, effectivePage, effectivePageSize);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static GridifyMapper<TodoTask> CreateMapper(CultureInfo culture)
    {
        var mapper = new GridifyMapper<TodoTask>(autoGenerateMappings: false);

        mapper.AddMap("title", task => task.Title, caseInsensitive: true);
        mapper.AddMap("description", task => task.Description, caseInsensitive: true);
        mapper.AddMap("status", task => task.Status.Title.Get(culture), caseInsensitive: true);
        mapper.AddMap("statusDescription", task => task.Status.Description.Get(culture), caseInsensitive: true);
        mapper.AddMap("priority", task => task.Priority.Title.Get(culture), caseInsensitive: true);
        mapper.AddMap("dueDate", task => task.DueDate);
        mapper.AddMap("createdAt", task => task.CreatedAt);

        return mapper;
    }
}
