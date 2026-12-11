namespace MultitonEnum.Generators.Tests;

public sealed class SkippedTypesTests
{
    [Fact]
    public void RunWithDuplicateValuesGeneratesNothing()
    {
        var run = GeneratorHarness.Run("""
            using MultitonEnums;

            namespace Sample;

            internal sealed partial class Status : MultitonEnum<Status>
            {
                public static readonly Status First = new(7, nameof(First));
                public static readonly Status Second = new(7, nameof(Second));

                private Status(int value, string name) : base(value, name)
                {
                }
            }
            """);

        Assert.Empty(run.Diagnostics);
        Assert.Empty(run.GeneratedTrees);
    }

    [Fact]
    public void RunWithOrdinaryClassGeneratesNothing()
    {
        var run = GeneratorHarness.Run("""
            namespace Sample;

            internal sealed class Status
            {
                public static readonly Status Draft = new();
            }
            """);

        Assert.Empty(run.Diagnostics);
        Assert.Empty(run.GeneratedTrees);
    }
}
