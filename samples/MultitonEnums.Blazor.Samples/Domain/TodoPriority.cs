using MultitonEnums;

namespace MultitonEnums.Blazor.Samples.Domain;

// The generator adds TodoPriorityKind, Kind, Match, [TypeConverter] and [JsonConverter].
public sealed partial class TodoPriority : MultitonEnum<TodoPriority>
{
    public static readonly TodoPriority Low = new(1, nameof(Low), new LocalizedText("Low", "Низький"));
    public static readonly TodoPriority Normal = new(2, nameof(Normal), new LocalizedText("Normal", "Звичайний"));
    public static readonly TodoPriority High = new(3, nameof(High), new LocalizedText("High", "Високий"));
    public static readonly TodoPriority Urgent = new(4, nameof(Urgent), new LocalizedText("Urgent", "Терміновий"));

    private TodoPriority(int value, string name, LocalizedText title) : base(value, name)
    {
        Title = title;
    }

    /// <summary>Gets the localized display value of the field.</summary>
    public LocalizedText Title { get; }
}
