using System.Runtime.InteropServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MultitonEnum.Generators.Tests;

/// <summary>Runs the generator over an in-memory snippet, the same way the compiler does.</summary>
internal static class GeneratorHarness
{
    private static readonly MetadataReference[] References =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "System.Runtime.dll")),
        MetadataReference.CreateFromFile(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "System.ComponentModel.TypeConverter.dll")),
        MetadataReference.CreateFromFile(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "System.ObjectModel.dll")),
        MetadataReference.CreateFromFile(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "System.Text.Json.dll")),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(List<>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(MultitonEnums.MultitonEnum<>).Assembly.Location)
    ];

    public static GeneratorRun Run(string source)
    {
        var compilation = CSharpCompilation.Create(
            "GeneratorTests",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new MultitonEnumGenerator());
        var updated = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

        return new GeneratorRun(updated, output, diagnostics);
    }
}

internal sealed class GeneratorRun(GeneratorDriver driver, Compilation output, IReadOnlyList<Diagnostic> diagnostics)
{
    public GeneratorDriver Driver { get; } = driver;

    public Compilation Output { get; } = output;

    public IReadOnlyList<Diagnostic> Diagnostics { get; } = diagnostics;

    public IReadOnlyList<SyntaxTree> GeneratedTrees { get; } = output.SyntaxTrees
        .Where(tree => tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
        .ToList();

    public Diagnostic? FindDiagnostic(string id) =>
        Diagnostics.SingleOrDefault(diagnostic => diagnostic.Id == id);

    public Diagnostic RequireDiagnostic(string id) =>
        FindDiagnostic(id) ?? throw new InvalidOperationException($"The generator did not report diagnostic '{id}'.");

    public INamedTypeSymbol RequireType(string metadataName) =>
        Output.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not produced by the generator.");
}
