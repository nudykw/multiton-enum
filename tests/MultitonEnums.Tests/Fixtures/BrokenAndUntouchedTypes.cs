using MultitonEnums;

namespace MultitonEnums.Tests.Fixtures;

public sealed class DuplicateValueStatus : MultitonEnum<DuplicateValueStatus>
{
    public static readonly DuplicateValueStatus First = new(7, nameof(First));
    public static readonly DuplicateValueStatus Second = new(7, nameof(Second));

    private DuplicateValueStatus(int value, string name) : base(value, name)
    {
    }
}

public sealed partial class DuplicateNameStatus : MultitonEnum<DuplicateNameStatus>
{
    public static readonly DuplicateNameStatus First = new(1, "Same");
    public static readonly DuplicateNameStatus Second = new(2, "Same");

    private DuplicateNameStatus(int value, string name) : base(value, name)
    {
    }
}

public sealed partial class UntouchedColor : MultitonEnum<UntouchedColor>
{
    public static readonly UntouchedColor Red = new(1, nameof(Red));
    public static readonly UntouchedColor Green = new(2, nameof(Green));

    private UntouchedColor(int value, string name) : base(value, name)
    {
    }
}
