using MultitonEnums;

namespace MultitonEnums.Tests.Fixtures;

public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft));
    public static readonly DocumentStatus Approved = new(2, nameof(Approved));
    public static readonly DocumentStatus Rejected = new(3, nameof(Rejected));

    private DocumentStatus(int value, string name) : base(value, name)
    {
    }
}
