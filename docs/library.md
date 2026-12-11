# The library

**[English](library.md) · [Українська](library.ua.md)** · [← README](../README.md)

`MultitonEnums` is one small assembly: `MultitonEnum<TSelf>`, a JSON converter and a `TypeConverter`.
Nothing outside the BCL. The generator ships separately (`MultitonEnums.Generators`).

## Install

**As packages.** The repository produces two packages:

| Package | Content |
|---|---|
| `MultitonEnums` | `lib/net10.0` — base type and converters; no dependencies |
| `MultitonEnums.Generators` | `analyzers/dotnet/cs` — the generator; nothing loads at runtime |

```powershell
dotnet add package MultitonEnums
dotnet add package MultitonEnums.Generators
```

They are not on NuGet.org yet. Until they are, pack and install from a folder feed:

```powershell
dotnet pack src\MultitonEnums\MultitonEnums.csproj --configuration Release --output artifacts
dotnet pack generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj --configuration Release --output artifacts
dotnet add package MultitonEnums --source artifacts
dotnet add package MultitonEnums.Generators --source artifacts
```

`MultitonEnums.Generators` places its assembly under `analyzers/dotnet/cs`, so a plain
`PackageReference` is enough — no `OutputItemType`, no runtime reference.

**As project references.**

```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```

`ReferenceOutputAssembly="false"` matters: without it the generator assembly is copied to the output and
referenced by the consumer, which is pointless and can clash with the compiler's own Roslyn.

## Declaring a type

`partial` (the generator adds members), `sealed` (recommended: it closes the set), one
`public static readonly` field per member with a **constant** `int`, and a private constructor.

```csharp
using MultitonEnums;

public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft));
    public static readonly DocumentStatus Approved = new(2, nameof(Approved));

    private DocumentStatus(int value, string name) : base(value, name)
    {
    }
}
```

That is the whole contract. Without the generator you write `Kind` and `Match` yourself; JSON and
binding still work, because both converter classes are public and can be registered explicitly.

## What the base type gives you

| Member | Behaviour |
|---|---|
| `Value` (`int`) | stable identifier; also the comparison and persistence value |
| `Name` (`string`) | unique name; what `ToString()` and JSON return |
| `All` | all members in declaration order; the same read-only list on every call |
| `FromValue` / `TryFromValue` | lookup by `Value`; the throwing version raises `ArgumentOutOfRangeException` |
| `FromName` / `TryFromName` | lookup by `Name`, ordinal and case-sensitive |
| `Equals` / `GetHashCode` | equality by `Value`; `GetHashCode() == Value` |
| `CompareTo`, `==`, `!=`, `<`, `<=`, `>`, `>=` | ordering by `Value`, no boxing |
| `ToString()` | `Name` |

The registry is per closed type. A second member with an already used `Value` or `Name` throws
`InvalidOperationException` from the constructor, so a duplicate fails at type initialization instead of
silently producing two "constants". `All`/`From*` run the deriving type's static constructor on demand
(`RuntimeHelpers.RunClassConstructor`), so the set is complete even when `All` is the first thing touched.

## Parity with `enum`

| Capability | Support |
|---|---|
| `DocumentStatus.Approved` | ✅ static field |
| `==`, `!=`, `<`, `<=`, `>`, `>=` | ✅ by `Value`, no boxing |
| `Equals` / `GetHashCode` | ✅ `GetHashCode == Value` |
| `ToString()` | ✅ `Name` |
| `Enum.GetValues` | ✅ `All` (declaration order, same list on every call) |
| `Enum.Parse` / `TryParse` / `IsDefined` | ✅ `FromName` / `TryFromName` / `FromValue` / `TryFromValue` |
| Sorting, `Distinct`, `OrderBy` | ✅ through `IComparable<TSelf>` |
| JSON as text | ✅ no registration — generated `[JsonConverter]`; `…Factory` for explicit configuration |
| Model binding / Gridify | ✅ through the generated `[TypeConverter]` |
| Exhaustive `switch` | ✅ `Kind` mirror (`CS8509`) or `Match` — see [switch-case.md](switch-case.md) |
| New fields / methods / derived members | ✅ the reason the pattern exists |
| A member implementing a foreign interface | ❌ (same as `enum`) |
| `case DocumentStatus.Approved:` | ❌ (a pattern needs a compile-time constant, `CS9135`) |

## Deliberate costs

The repository builds with `AnalysisMode=All`, SonarAnalyzer and warnings-as-errors. Three rules are
suppressed in `.editorconfig`, each for a reason; `CA1036`/`S1210` are satisfied instead of suppressed by
implementing the relational operators.

| Rule | Why it is disabled |
|---|---|
| `CA1000` | the static registry and lookup live in the generic base `MultitonEnum<TSelf>` — the essence of the CRTP pattern |
| `CA1711` | the name intentionally ends with `Enum`, by analogy with `System.Enum` |
| `S4035` | the base is intentionally not `sealed`: derived types extend the members while equality stays on `Value` |
| `CA1062`, `CA1031`, `CA2007`, `CA1812`, `CS8618` | relaxed to keep guard-clause, async and internal-type declarations readable |

Additionally in `Directory.Build.props` (`NoWarn`): `CS1591`, `CS8524`, `CA1008`. The last two are the
price of the `Kind` mirror — see [switch-case.md](switch-case.md). Both are suppressed inside the generated
file with `#pragma`, so a consumer does not need them in its own `NoWarn` because of the generator; your
own exhaustive `switch` over `Kind` still needs `CS8524` suppressed.

## Limits

- **JSON for derived members.** The converter factory builds a converter only for the multiton itself
  (`Priority`), because the CRTP constraint `TSelf : MultitonEnum<TSelf>` does not hold for
  `CriticalPriority`. Declare such properties as the base type to keep the textual form; a member with its
  own type is serialised by the default contract.
- **Duplicates fail fast.** A repeated `Value` or `Name` breaks static initialization
  (`TypeInitializationException` → `InvalidOperationException`) — deliberately.
- **No runtime registration.** Plugins and database-backed dictionaries are out of scope: a growing set
  breaks `switch` exhaustiveness and the order of `All`. A value that changes at runtime is a table, not a
  type.
- **A derived member type is only a member.** It gets no `Kind` of its own; only the base multiton has one.

## Platforms

| Target | Status |
|---|---|
| `net10.0` (library TFM) | ✅ the TFM of every project here; runtime 10.0.16 |
| `net11.0` consumer | ✅ references the `net10.0` assembly unchanged; runtime 11.0.1 |
| .NET 8 / .NET 9 | ⚠️ requires changing `TargetFramework`; no API above .NET 10 is used, but this configuration was not built here |
| .NET Framework / `netstandard2.0` | ❌ not built (offline package cache); needed only for Visual Studio's compiler |
| ASP.NET Core, EF Core 10, Gridify 2.20.0, Blazor | ✅ see the [samples](../samples) |
| SDK 10.0.405 and 11.0.101 | ✅ generator loads on both (it is compiled against Roslyn 4.5.0) |

There is no `global.json`: the installed SDK is used.

## Build and test

```powershell
dotnet build MultitonEnums.slnx
dotnet run --project tools\MultitonEnums.TestRunner\MultitonEnums.TestRunner.csproj   # Passed: 81
```

`dotnet test` is the canonical command where the VSTest testhost is allowed the access it needs; some
sandboxed environments deny it, which is why the in-process runner exists — it executes the same `[Fact]`
methods. CI always uses `dotnet test`.
