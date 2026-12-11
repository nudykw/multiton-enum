namespace MultitonEnum.Generators.Tests;

/// <summary>Snippets compiled by <see cref="GeneratorHarness"/>; one place so tests stay in sync.</summary>
internal static class Snippets
{
    public const string ValidStatus = """
        using MultitonEnums;

        namespace Sample;

        internal sealed partial class Status : MultitonEnum<Status>
        {
            public static readonly Status Draft = new(1, nameof(Draft));
            public static readonly Status Approved = new(2, nameof(Approved));

            private Status(int value, string name) : base(value, name)
            {
            }
        }
        """;

    public const string NonPartialStatus = """
        using MultitonEnums;

        namespace Sample;

        internal sealed class Status : MultitonEnum<Status>
        {
            public static readonly Status Draft = new(1, nameof(Draft));

            private Status(int value, string name) : base(value, name)
            {
            }
        }
        """;
}
