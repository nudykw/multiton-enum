using MultitonEnums;

namespace MultitonEnums.Blazor.Samples.Domain;

// The generator adds TodoStatusKind, Kind, Match, [TypeConverter] and [JsonConverter].
// Title and Description are localized: the visible value of the field depends on the
// culture of the request, and so do filtering and sorting (see TodoQueryService).
public sealed partial class TodoStatus : MultitonEnum<TodoStatus>
{
    public static readonly TodoStatus New = new(
        1,
        nameof(New),
        new LocalizedText("New", "Нове"),
        new LocalizedText("Captured, but work has not started yet.", "Задачу зафіксовано, але роботу ще не розпочато."));

    public static readonly TodoStatus InProgress = new(
        2,
        nameof(InProgress),
        new LocalizedText("In progress", "У роботі"),
        new LocalizedText("Work has started and is still running.", "Роботу розпочато, вона триває."));

    public static readonly TodoStatus Blocked = new(
        3,
        nameof(Blocked),
        new LocalizedText("Blocked", "Заблоковано"),
        new LocalizedText("Waiting on a dependency or a decision.", "Очікує на залежність або рішення."));

    public static readonly TodoStatus Done = new(
        4,
        nameof(Done),
        new LocalizedText("Done", "Виконано"),
        new LocalizedText("Completed and verified.", "Виконано та перевірено."));

    private TodoStatus(int value, string name, LocalizedText title, LocalizedText description) : base(value, name)
    {
        Title = title;
        Description = description;
    }

    /// <summary>Gets the localized display value of the field.</summary>
    public LocalizedText Title { get; }

    /// <summary>Gets the localized description of the value; the sample only searches it.</summary>
    public LocalizedText Description { get; }
}
