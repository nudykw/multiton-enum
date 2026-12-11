using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MultitonEnum.Generators;

/// <summary>
/// Generates, for every type deriving from <c>MultitonEnum&lt;TSelf&gt;</c>, the <c>Kind</c> mirror enum,
/// the <c>Kind</c> property and the exhaustive <c>Match</c> method, so a multiton type does not have
/// to repeat them by hand.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class MultitonEnumGenerator : IIncrementalGenerator
{
    private const string MultitonEnumTypeName = "MultitonEnum";
    private const string MultitonEnumsNamespace = "MultitonEnums";

    private static readonly DiagnosticDescriptor MustBePartial = new(
        id: "MTN0001",
        title: "MultitonEnum type must be partial",
        messageFormat: "'{0}' derives from MultitonEnum<'{0}'> and must be declared 'partial' so that Kind and Match can be generated",
        category: "MultitonEnum.Generator",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ValueMustBeConstant = new(
        id: "MTN0002",
        title: "Multiton member value must be a constant",
        messageFormat: "The value of '{0}' must be a constant int passed to the base constructor, because it becomes the enum member value",
        category: "MultitonEnum.Generator",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var results = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidate(node),
                static (syntaxContext, cancellationToken) => Analyze(syntaxContext, cancellationToken))
            .Where(static result => result is not null)
            .Select(static (result, _) => result!);

        context.RegisterSourceOutput(results, static (productionContext, result) =>
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                productionContext.ReportDiagnostic(diagnostic);
            }

            if (result.Source is not null)
            {
                productionContext.AddSource(result.HintName, SourceText.From(result.Source, Encoding.UTF8));
            }
        });
    }

    private static bool IsCandidate(SyntaxNode node) =>
        node is ClassDeclarationSyntax { BaseList.Types.Count: > 0 } declaration
        && declaration.BaseList.Types.Any(baseType =>
            GetGenericName(baseType.Type) is { Identifier.ValueText: MultitonEnumTypeName });

    private static GenericNameSyntax? GetGenericName(TypeSyntax type) => type switch
    {
        GenericNameSyntax generic => generic,
        QualifiedNameSyntax { Right: GenericNameSyntax generic } => generic,
        AliasQualifiedNameSyntax { Name: GenericNameSyntax generic } => generic,
        _ => null
    };

    private static GenerationResult? Analyze(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not { } type
            || !TryGetMultitonBase(type, out var selfType)
            || !SymbolEqualityComparer.Default.Equals(selfType, type)
            || type.IsGenericType
            || type.ContainingType is not null)
        {
            return null;
        }

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var members = CollectMembers(context.SemanticModel, type, diagnostics, cancellationToken);

        if (members.Count == 0)
        {
            // CollectMembers may have rejected every member (e.g. a non-constant value): keep those
            // diagnostics, otherwise the build would silently produce no Kind/Match.
            return diagnostics.Count > 0
                ? new GenerationResult(HintName(type), null, diagnostics.ToImmutable())
                : null;
        }

        // Duplicate values would produce duplicate case labels in the generated switch; such a type
        // is invalid at runtime anyway (the base constructor throws), so generation is skipped.
        if (members.Select(static member => member.Value).Distinct().Count() != members.Count)
        {
            return null;
        }

        if (!IsPartial(type))
        {
            diagnostics.Add(Diagnostic.Create(MustBePartial, declaration.Identifier.GetLocation(), type.Name));
            return new GenerationResult(HintName(type), null, diagnostics.ToImmutable());
        }

        return new GenerationResult(HintName(type), BuildSource(type, members), diagnostics.ToImmutable());
    }

    private static List<MemberModel> CollectMembers(
        SemanticModel semanticModel,
        INamedTypeSymbol type,
        ImmutableArray<Diagnostic>.Builder diagnostics,
        CancellationToken cancellationToken)
    {
        var members = new List<MemberModel>();

        foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
        {
            if (!field.IsStatic
                || !field.IsReadOnly
                || field.DeclaredAccessibility != Accessibility.Public
                || !DerivesFrom(field.Type, type))
            {
                continue;
            }

            if (field.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is not VariableDeclaratorSyntax declarator
                || GetCreation(declarator) is not { ArgumentList.Arguments.Count: > 0 } creation)
            {
                continue;
            }

            var value = semanticModel.GetConstantValue(creation.ArgumentList.Arguments[0].Expression, cancellationToken);

            if (value is not { HasValue: true, Value: int constantValue })
            {
                diagnostics.Add(Diagnostic.Create(ValueMustBeConstant, declarator.Identifier.GetLocation(), field.Name));
                return [];
            }

            members.Add(new MemberModel(field.Name, constantValue, declarator.SpanStart));
        }

        members.Sort(static (left, right) => left.Position.CompareTo(right.Position));
        return members;
    }

    private static BaseObjectCreationExpressionSyntax? GetCreation(VariableDeclaratorSyntax declarator) =>
        declarator.Initializer?.Value switch
        {
            ObjectCreationExpressionSyntax creation => creation,
            ImplicitObjectCreationExpressionSyntax creation => creation,
            _ => null
        };

    private static bool TryGetMultitonBase(INamedTypeSymbol type, out ITypeSymbol? selfType)
    {
        for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType is { IsGenericType: true, TypeArguments.Length: 1 }
                && baseType.Name == MultitonEnumTypeName
                && baseType.ContainingNamespace?.ToDisplayString() == MultitonEnumsNamespace)
            {
                selfType = baseType.TypeArguments[0];
                return true;
            }
        }

        selfType = null;
        return false;
    }

    private static bool DerivesFrom(ITypeSymbol candidate, ITypeSymbol expected)
    {
        for (var current = candidate; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, expected))
            {
                return true;
            }
        }

        return false;
    }

    private static string HintName(INamedTypeSymbol type) => $"{type.Name}.MultitonEnum.g.cs";

    private static string BuildSource(INamedTypeSymbol type, List<MemberModel> members)
    {
        var kindTypeName = type.Name + "Kind";
        var accessibility = type.DeclaredAccessibility == Accessibility.Public ? "public" : "internal";
        var hasNamespace = !type.ContainingNamespace.IsGlobalNamespace;

        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine("using System;");
        source.AppendLine();
        // The generated switch is intentionally exhaustive: the enum mirrors registered member values,
        // so unnamed values cannot occur. Suppressing here keeps the generator self-contained: a
        // consuming project does not have to add CS8524/CA1008 to its NoWarn just to build.
        source.AppendLine("#pragma warning disable CS8524");
        source.AppendLine("#pragma warning disable CA1008");
        source.AppendLine();

        if (hasNamespace)
        {
            source.Append("namespace ").Append(type.ContainingNamespace.ToDisplayString()).AppendLine(";");
            source.AppendLine();
        }

        source.Append(accessibility).Append(" enum ").Append(kindTypeName).AppendLine();
        source.AppendLine("{");

        foreach (var member in members)
        {
            source.Append("    ").Append(member.Name).Append(" = ")
                .Append(member.Value.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
        }

        source.AppendLine("}");
        source.AppendLine();
        source.Append("[System.ComponentModel.TypeConverterAttribute(typeof(global::").Append(MultitonEnumsNamespace)
            .Append(".ComponentModel.MultitonEnumTypeConverter<").Append(type.Name).AppendLine(">))]");
        source.Append("[System.Text.Json.Serialization.JsonConverterAttribute(typeof(global::").Append(MultitonEnumsNamespace)
            .Append(".Serialization.MultitonEnumJsonConverter<").Append(type.Name).AppendLine(">))]");
        source.Append(accessibility).Append(" partial class ").Append(type.Name).AppendLine();
        source.AppendLine("{");
        source.Append("    public ").Append(kindTypeName).Append(" Kind => (").Append(kindTypeName).AppendLine(")Value;");
        source.AppendLine();
        source.Append("    public TResult Match<TResult>(").AppendLine();

        for (var index = 0; index < members.Count; index++)
        {
            source.Append("        Func<").Append(type.Name).Append(", TResult> on").Append(members[index].Name);
            source.AppendLine(index == members.Count - 1 ? ")" : ",");
        }

        source.AppendLine("        => Kind switch");
        source.AppendLine("        {");

        foreach (var member in members)
        {
            source.Append("            ").Append(kindTypeName).Append('.').Append(member.Name)
                .Append(" => on").Append(member.Name).AppendLine("(this),");
        }

        source.AppendLine("        };");
        source.AppendLine("}");

        return source.ToString();
    }

    private sealed record MemberModel(string Name, int Value, int Position);

    private sealed record GenerationResult(string HintName, string? Source, ImmutableArray<Diagnostic> Diagnostics);

    private static bool IsPartial(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Any(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax declaration
            && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
}
