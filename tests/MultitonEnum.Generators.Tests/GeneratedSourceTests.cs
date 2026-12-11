using Microsoft.CodeAnalysis;

namespace MultitonEnum.Generators.Tests;

public sealed class GeneratedSourceTests
{
    [Fact]
    public void RunWithPartialMultitonGeneratesKindMatchAndEnum()
    {
        var run = GeneratorHarness.Run(Snippets.ValidStatus);

        Assert.Empty(run.Diagnostics);
        Assert.Single(run.GeneratedTrees);

        var kind = run.RequireType("Sample.StatusKind");
        var constantFields = kind.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue).ToList();

        Assert.Equal(2, constantFields.Count);
        Assert.Equal(["Draft", "Approved"], constantFields.Select(field => field.Name));
        Assert.Equal([1, 2], constantFields.Select(field => (int)field.ConstantValue!));

        var status = run.RequireType("Sample.Status");
        Assert.Single(status.GetMembers("Kind"));
        Assert.Single(status.GetMembers("Match"));
        Assert.Empty(run.Output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void RunEmitsFrameworkAttributes()
    {
        var run = GeneratorHarness.Run(Snippets.ValidStatus);

        var attributeNames = run.RequireType("Sample.Status")
            .GetAttributes()
            .Select(attribute => attribute.AttributeClass?.ToDisplayString())
            .ToList();

        Assert.Contains("System.ComponentModel.TypeConverterAttribute", attributeNames);
        Assert.Contains("System.Text.Json.Serialization.JsonConverterAttribute", attributeNames);
    }

    [Fact]
    public void RunWithQualifiedBaseNameGeneratesKind()
    {
        var run = GeneratorHarness.Run("""
            namespace Sample;

            internal sealed partial class Status : MultitonEnums.MultitonEnum<Status>
            {
                public static readonly Status Draft = new(1, nameof(Draft));

                private Status(int value, string name) : base(value, name)
                {
                }
            }
            """);

        Assert.Empty(run.Diagnostics);
        Assert.Single(run.GeneratedTrees);

        var constantField = Assert.Single(
            run.RequireType("Sample.StatusKind").GetMembers().OfType<IFieldSymbol>(),
            field => field.HasConstantValue);

        Assert.Equal("Draft", constantField.Name);
    }

    [Fact]
    public void RunWithDerivedMemberTypeGeneratesOnlyForTheMultitonType()
    {
        var run = GeneratorHarness.Run("""
            using MultitonEnums;

            namespace Sample;

            internal partial class Priority : MultitonEnum<Priority>
            {
                public static readonly Priority Low = new(10, nameof(Low));
                public static readonly Critical Highest = new(30, nameof(Highest), escalationMinutes: 15);

                protected Priority(int value, string name) : base(value, name)
                {
                }
            }

            internal sealed class Critical : Priority
            {
                internal Critical(int value, string name, int escalationMinutes) : base(value, name) =>
                    EscalationMinutes = escalationMinutes;

                public int EscalationMinutes { get; }
            }
            """);

        Assert.Empty(run.Diagnostics);
        var generatedTree = Assert.Single(run.GeneratedTrees);

        Assert.EndsWith("Priority.MultitonEnum.g.cs", generatedTree.FilePath, StringComparison.Ordinal);
        Assert.Equal(2, run.RequireType("Sample.PriorityKind").GetMembers().OfType<IFieldSymbol>().Count(field => field.HasConstantValue));
        Assert.Null(run.Output.GetTypeByMetadataName("Sample.CriticalKind"));
    }
}
