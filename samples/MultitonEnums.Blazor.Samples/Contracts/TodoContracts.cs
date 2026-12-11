using System.Globalization;
using MultitonEnums.Blazor.Samples.Data;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Contracts;

/// <summary>A task as the API returns it: the status travels as a stable name plus its localized texts.</summary>
public sealed record TodoTaskDto(
    int Id,
    string Title,
    string Description,
    string StatusName,
    string StatusTitle,
    string StatusDescription,
    string PriorityName,
    string PriorityTitle,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt)
{
    public static TodoTaskDto From(TodoTask task, CultureInfo culture) => new(
        task.Id,
        task.Title,
        task.Description,
        task.Status.Name,
        task.Status.Title.Get(culture),
        task.Status.Description.Get(culture),
        task.Priority.Name,
        task.Priority.Title.Get(culture),
        task.DueDate,
        task.CreatedAt);
}

/// <summary>One page of tasks plus the number of rows the filter matched.</summary>
public sealed record TodoTaskPageDto(IReadOnlyList<TodoTaskDto> Items, int TotalCount, int Page, int PageSize);

/// <summary>One entry of the localized dropdowns/lists of the board.</summary>
public sealed record TodoOptionDto(int Value, string Name, string Title, string Description)
{
    public static TodoOptionDto From(TodoStatus status, CultureInfo culture) => new(
        status.Value,
        status.Name,
        status.Title.Get(culture),
        status.Description.Get(culture));

    public static TodoOptionDto From(TodoPriority priority, CultureInfo culture) => new(
        priority.Value,
        priority.Name,
        priority.Title.Get(culture),
        string.Empty);
}

/// <summary>The localized status and priority vocabularies.</summary>
public sealed record TodoOptionsDto(IReadOnlyList<TodoOptionDto> Statuses, IReadOnlyList<TodoOptionDto> Priorities)
{
    public static TodoOptionsDto From(CultureInfo culture) => new(
        TodoStatus.All.Select(status => TodoOptionDto.From(status, culture)).ToList(),
        TodoPriority.All.Select(priority => TodoOptionDto.From(priority, culture)).ToList());
}

/// <summary>Create/update body: the multiton travels as its name (or number) through the generated converter.</summary>
public sealed record SaveTodoTaskRequest(
    string Title,
    string? Description,
    TodoStatus Status,
    TodoPriority Priority,
    DateOnly? DueDate);

/// <summary>Selected culture, so the client can ask for a specific language on every call.</summary>
public sealed record TodoQuery(string Culture, string? Filter, string OrderBy, int Page, int PageSize);
