namespace MultitonEnums.Blazor.Samples.Domain;

/// <summary>Chrome strings of the board, in English and Ukrainian.</summary>
/// <remarks>
/// Field values and their descriptions are localized by <see cref="TodoStatus"/> itself; this type
/// only holds the labels the page needs so the whole UI follows the selected language.
/// </remarks>
public sealed record UiStrings
{
    public static UiStrings English { get; } = new()
    {
        AppTitle = "Task board",
        Subtitle = "Blazor static SSR + WebApi + Gridify. The selected language changes values, sorting and filtering.",
        Language = "Language",
        FilterTitle = "Filter and sort",
        SearchLabel = "Search title or description",
        SearchPlaceholder = "e.g. report",
        StatusLabel = "Status",
        PriorityLabel = "Priority",
        AllStatuses = "All statuses",
        AllPriorities = "All priorities",
        DescriptionSearchLabel = "Search status description",
        DescriptionSearchPlaceholder = "e.g. dependency",
        SortLabel = "Sort by",
        SortStatus = "Status (localized)",
        SortPriority = "Priority (localized)",
        SortCreated = "Newest first",
        SortDueDate = "Due date",
        SortTitle = "Title",
        Refresh = "Refresh",
        Reset = "Reset filters",
        ApplyStatus = "Set",
        DescriptionHint = "The status description is localized too, but it is only searched, never sorted.",
        TasksTitle = "Tasks",
        Total = "Total",
        Loading = "Loading…",
        NoTasks = "No tasks match the current filter.",
        ErrorPrefix = "Request failed:",
        NewTaskTitle = "New task",
        TitleLabel = "Title",
        DescriptionLabel = "Description",
        DueLabel = "Due date",
        AddTask = "Add task",
        TitleRequired = "Enter a title to create a task.",
        ColumnTitle = "Title",
        ColumnStatus = "Status",
        ColumnPriority = "Priority",
        ColumnDue = "Due",
        ColumnCreated = "Created",
        ColumnActions = "Actions",
        Advance = "Advance",
        Delete = "Delete",
        PreviousPage = "Previous",
        NextPage = "Next",
        PageLabel = "Page",
        OfLabel = "of",
        LegendTitle = "Status descriptions",
        LegendHint = "Localized values, available for search only.",
        NotFound = "Page not found."
    };

    public static UiStrings Ukrainian { get; } = new()
    {
        AppTitle = "Дошка задач",
        Subtitle = "Blazor static SSR + WebApi + Gridify. Обрана мова змінює значення, сортування й фільтрацію.",
        Language = "Мова",
        FilterTitle = "Фільтр і сортування",
        SearchLabel = "Пошук за назвою або описом",
        SearchPlaceholder = "наприклад, звіт",
        StatusLabel = "Статус",
        PriorityLabel = "Пріоритет",
        AllStatuses = "Усі статуси",
        AllPriorities = "Усі пріоритети",
        DescriptionSearchLabel = "Пошук за описом статусу",
        DescriptionSearchPlaceholder = "наприклад, залежність",
        SortLabel = "Сортувати за",
        SortStatus = "Статус (локалізовано)",
        SortPriority = "Пріоритет (локалізовано)",
        SortCreated = "Спочатку нові",
        SortDueDate = "Дата виконання",
        SortTitle = "Назва",
        Refresh = "Оновити",
        Reset = "Скинути фільтри",
        ApplyStatus = "Застосувати",
        DescriptionHint = "Опис статусу теж локалізований, але за ним лише шукають — його не сортують.",
        TasksTitle = "Задачі",
        Total = "Усього",
        Loading = "Завантаження…",
        NoTasks = "Немає задач за поточним фільтром.",
        ErrorPrefix = "Запит не вдався:",
        NewTaskTitle = "Нова задача",
        TitleLabel = "Назва",
        DescriptionLabel = "Опис",
        DueLabel = "Дата виконання",
        AddTask = "Додати задачу",
        TitleRequired = "Введіть назву, щоб створити задачу.",
        ColumnTitle = "Назва",
        ColumnStatus = "Статус",
        ColumnPriority = "Пріоритет",
        ColumnDue = "Виконати до",
        ColumnCreated = "Створено",
        ColumnActions = "Дії",
        Advance = "Далі",
        Delete = "Видалити",
        PreviousPage = "Назад",
        NextPage = "Далі",
        PageLabel = "Сторінка",
        OfLabel = "з",
        LegendTitle = "Описи статусів",
        LegendHint = "Локалізовані значення, доступні лише для пошуку.",
        NotFound = "Сторінку не знайдено."
    };

    public required string AppTitle { get; init; }

    public required string Subtitle { get; init; }

    public required string Language { get; init; }

    public required string FilterTitle { get; init; }

    public required string SearchLabel { get; init; }

    public required string SearchPlaceholder { get; init; }

    public required string StatusLabel { get; init; }

    public required string PriorityLabel { get; init; }

    public required string AllStatuses { get; init; }

    public required string AllPriorities { get; init; }

    public required string DescriptionSearchLabel { get; init; }

    public required string DescriptionSearchPlaceholder { get; init; }

    public required string SortLabel { get; init; }

    public required string SortStatus { get; init; }

    public required string SortPriority { get; init; }

    public required string SortCreated { get; init; }

    public required string SortDueDate { get; init; }

    public required string SortTitle { get; init; }

    public required string Refresh { get; init; }

    public required string Reset { get; init; }

    public required string ApplyStatus { get; init; }

    public required string DescriptionHint { get; init; }

    public required string TasksTitle { get; init; }

    public required string Total { get; init; }

    public required string Loading { get; init; }

    public required string NoTasks { get; init; }

    public required string ErrorPrefix { get; init; }

    public required string NewTaskTitle { get; init; }

    public required string TitleLabel { get; init; }

    public required string DescriptionLabel { get; init; }

    public required string DueLabel { get; init; }

    public required string AddTask { get; init; }

    public required string TitleRequired { get; init; }

    public required string ColumnTitle { get; init; }

    public required string ColumnStatus { get; init; }

    public required string ColumnPriority { get; init; }

    public required string ColumnDue { get; init; }

    public required string ColumnCreated { get; init; }

    public required string ColumnActions { get; init; }

    public required string Advance { get; init; }

    public required string Delete { get; init; }

    public required string PreviousPage { get; init; }

    public required string NextPage { get; init; }

    public required string PageLabel { get; init; }

    public required string OfLabel { get; init; }

    public required string LegendTitle { get; init; }

    public required string LegendHint { get; init; }

    public required string NotFound { get; init; }

    /// <summary>Returns the strings for the requested culture, English being the fallback.</summary>
    public static UiStrings For(string? culture) =>
        Cultures.Resolve(culture).TwoLetterISOLanguageName == Cultures.Ukrainian ? Ukrainian : English;
}
