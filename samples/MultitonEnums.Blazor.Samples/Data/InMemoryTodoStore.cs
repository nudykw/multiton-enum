using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Data;

/// <summary>
/// Stand-in store so the sample runs without a database. It exposes <see cref="IQueryable{T}"/>,
/// exactly what a DbSet exposes, so the Gridify calls in <c>TodoQueryService</c> stay unchanged
/// after swapping in EF Core.
/// </summary>
public sealed class InMemoryTodoStore
{
    private static readonly DateTimeOffset SeedStart = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly object gate = new();
    private readonly List<TodoTask> tasks = [];
    private int nextId = 1;

    /// <summary>Gets a snapshot of the tasks as a queryable, so a request never sees a mutating list.</summary>
    public IQueryable<TodoTask> Query
    {
        get
        {
            lock (gate)
            {
                return new List<TodoTask>(tasks).AsQueryable();
            }
        }
    }

    /// <summary>Creates the seeded board: two tasks per status, so sorting and filtering are visible.</summary>
    public static InMemoryTodoStore WithSamples()
    {
        var store = new InMemoryTodoStore();

        store.Add(
            "Prepare sprint report",
            "Collect velocity, open risks and the demo script.",
            TodoStatus.InProgress,
            TodoPriority.High,
            new DateOnly(2026, 12, 15));

        store.Add(
            "Fix login redirect",
            "The redirect drops the invite token for new users.",
            TodoStatus.New,
            TodoPriority.Urgent,
            new DateOnly(2026, 12, 12));

        store.Add(
            "Review access rules",
            "Compare the role matrix with the approved policy.",
            TodoStatus.Blocked,
            TodoPriority.High,
            new DateOnly(2026, 12, 3));

        store.Add(
            "Polish dashboard layout",
            "Align the tiles and remove the double scrollbar.",
            TodoStatus.Done,
            TodoPriority.Normal,
            new DateOnly(2026, 12, 8));

        store.Add(
            "Write onboarding guide",
            "Describe the first-day checklist for a new teammate.",
            TodoStatus.New,
            TodoPriority.Low,
            null);

        store.Add(
            "Update PostgreSQL indexes",
            "Add the covering index for the task list query.",
            TodoStatus.InProgress,
            TodoPriority.Urgent,
            new DateOnly(2026, 12, 18));

        store.Add(
            "Archive obsolete documents",
            "Move last year's exports to cold storage.",
            TodoStatus.Done,
            TodoPriority.Low,
            null);

        store.Add(
            "Plan next iteration",
            "Collect candidate features before the planning meeting.",
            TodoStatus.Blocked,
            TodoPriority.Normal,
            new DateOnly(2026, 12, 10));

        return store;
    }

    /// <summary>Adds a task and returns it, with an id and a creation timestamp already assigned.</summary>
    public TodoTask Add(
        string title,
        string description,
        TodoStatus status,
        TodoPriority priority,
        DateOnly? dueDate)
    {
        lock (gate)
        {
            var task = new TodoTask
            {
                Id = nextId,
                Title = title,
                Description = description,
                Status = status,
                Priority = priority,
                DueDate = dueDate,
                CreatedAt = SeedStart.AddDays(nextId - 1)
            };

            nextId++;
            tasks.Add(task);
            return task;
        }
    }

    /// <summary>Returns the task with the given id, or <see langword="null"/> when it does not exist.</summary>
    public TodoTask? Find(int id)
    {
        lock (gate)
        {
            return tasks.Find(task => task.Id == id);
        }
    }

    /// <summary>Replaces the editable fields of a task; returns <see langword="null"/> when it does not exist.</summary>
    public TodoTask? Update(
        int id,
        string title,
        string description,
        TodoStatus status,
        TodoPriority priority,
        DateOnly? dueDate)
    {
        lock (gate)
        {
            var task = tasks.Find(candidate => candidate.Id == id);

            if (task is null)
            {
                return null;
            }

            task.Title = title;
            task.Description = description;
            task.Status = status;
            task.Priority = priority;
            task.DueDate = dueDate;
            return task;
        }
    }

    /// <summary>Removes a task; returns <see langword="false"/> when it does not exist.</summary>
    public bool Delete(int id)
    {
        lock (gate)
        {
            return tasks.RemoveAll(task => task.Id == id) > 0;
        }
    }
}
