using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Data;

/// <summary>A task of the board; the store keeps instances in memory, the shape matches a DbSet.</summary>
public sealed class TodoTask
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the free-text description typed by the user (not localized).</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Gets or sets the localized value field: its text depends on the request culture.</summary>
    public TodoStatus Status { get; set; } = TodoStatus.New;

    public TodoPriority Priority { get; set; } = TodoPriority.Normal;

    public DateOnly? DueDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
