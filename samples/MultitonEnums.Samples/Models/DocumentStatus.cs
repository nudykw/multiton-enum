using MultitonEnums;

namespace MultitonEnums.Samples.Models;

// The generator adds DocumentStatusKind, Kind and Match; the type only declares its members.
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { DisplayName = "Чернетка" };

    public static readonly DocumentStatus Approved = new(2, nameof(Approved))
    {
        DisplayName = "Затверджено",
        IsTerminal = true
    };

    public static readonly DocumentStatus Rejected = new(3, nameof(Rejected))
    {
        DisplayName = "Відхилено",
        IsTerminal = true
    };

    private DocumentStatus(int value, string name) : base(value, name) => DisplayName = name;

    public string DisplayName { get; private init; }

    public bool IsTerminal { get; private init; }
}
