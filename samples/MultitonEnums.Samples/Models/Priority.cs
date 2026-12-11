using MultitonEnums;

namespace MultitonEnums.Samples.Models;

public partial class Priority : MultitonEnum<Priority>
{
    public static readonly Priority Low = new(10, nameof(Low));

    public static readonly Priority Normal = new(20, nameof(Normal));

    public static readonly CriticalPriority Critical = new(30, nameof(Critical), escalationMinutes: 15);

    protected Priority(int value, string name) : base(value, name)
    {
    }
}

public sealed class CriticalPriority : Priority
{
    internal CriticalPriority(int value, string name, int escalationMinutes) : base(value, name) =>
        EscalationMinutes = escalationMinutes;

    public int EscalationMinutes { get; }
}
