using System.Globalization;
using Microsoft.CodeAnalysis;

namespace MultitonEnum.Generators.Tests;

public sealed class DiagnosticTests
{
    [Fact]
    public void RunWhenTypeIsNotPartialReportsMtn0001()
    {
        var run = GeneratorHarness.Run(Snippets.NonPartialStatus);

        var diagnostic = run.RequireDiagnostic("MTN0001");

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("partial", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(run.GeneratedTrees);
    }

    [Fact]
    public void RunWhenMemberValueIsNotConstantReportsMtn0002()
    {
        var run = GeneratorHarness.Run("""
            using MultitonEnums;

            namespace Sample;

            internal sealed partial class Status : MultitonEnum<Status>
            {
                public static readonly Status Draft = new(DefaultValue(), nameof(Draft));

                private Status(int value, string name) : base(value, name)
                {
                }

                private static int DefaultValue() => 1;
            }
            """);

        var diagnostic = run.RequireDiagnostic("MTN0002");

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("constant", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(run.GeneratedTrees);
    }
}
