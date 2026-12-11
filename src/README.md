# MultitonEnums — the library

**[English](README.md) · [Українська](README.ua.md)** · [← Root README](../README.md)

`MultitonEnum<TSelf>` turns a **closed set of values** into a class hierarchy: every member is a
singleton instance of the deriving type, registered once, reachable by value and by name, and free to
carry any additional fields. You use it like an `enum` (`Status.Approved`, `==`, sorting, `ToString()`,
parsing), but you can extend it (`DisplayName`, `IsTerminal`, `EscalationMinutes`, derived members).

```csharp
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { DisplayName = "Draft" };
    public static readonly DocumentStatus Approved = new(2, nameof(Approved)) { DisplayName = "Approved", IsTerminal = true };

    private DocumentStatus(int value, string name) : base(value, name) => DisplayName = name;

    public string DisplayName { get; private init; }
    public bool IsTerminal { get; private init; }
}
```

## What the base type gives you

| Member | Behaviour |
|---|---|
| `Value` (`int`) | the stable identifier; it is also the comparison and persistence value |
| `Name` (`string`) | the unique name; what `ToString()` and JSON return |
| `All` | all members in declaration order; the same array on every call |
| `FromValue` / `TryFromValue` | lookup by `Value`; the throwing version raises `ArgumentOutOfRangeException` |
| `FromName` / `TryFromName` | lookup by `Name`, ordinal and case-sensitive |
| `Equals` / `GetHashCode` | equality by `Value`; `GetHashCode() == Value` |
| `CompareTo`, `==`, `!=`, `<`, `<=`, `>`, `>=` | ordering by `Value`, no boxing |
| `ToString()` | `Name` |

Registering a second member with an already used `Value` or `Name` throws
`InvalidOperationException` from the constructor, so a duplicate fails at type initialization instead
of silently producing two "constants" with the same value. `All`/`From*` run the deriving type's static
constructor on demand (`RuntimeHelpers.RunClassConstructor`), so the registry is complete even when
`All` is the first thing you touch.

## What is in this folder

| File | Purpose |
|---|---|
| `MultitonEnum.cs` | the abstract CRTP base: `Value`, `Name`, registry, lookup, equality, ordering |
| `Serialization/MultitonEnumJsonConverter.cs` | `MultitonEnumJsonConverter<TSelf>` and `MultitonEnumJsonConverterFactory` for `System.Text.Json` |
| `ComponentModel/MultitonEnumTypeConverter.cs` | `MultitonEnumTypeConverter<TSelf>` for `System.ComponentModel` consumers (model binding, Gridify) |

The `[JsonConverter]` and `[TypeConverter]` attributes on your type are added by the separate Roslyn
generator — see [`../generators/MultitonEnum.Generators/README.md`](../generators/MultitonEnum.Generators/README.md).
Both converter classes are public, so they also work without the generator, registered explicitly.

## Supported frameworks

Verified by real builds and runs on this machine:

| Target | Status | Notes |
|---|---|---|
| `net10.0` (library TFM) | ✅ | the TFM of every project in this repository; runtime 10.0.16 |
| `net11.0` consumer | ✅ | references the `net10.0` assembly unchanged; runtime 11.0.1 |
| .NET 8 / .NET 9 | ⚠️ retarget needed | the library targets `net10.0`, so a lower TFM requires changing `TargetFramework` and rebuilding — there is no API above .NET 10 in the code, but this configuration was not built here |
| .NET Framework / `netstandard2.0` | ❌ not built | the offline package cache has no `NETStandard.Library`; one TFM change with network access, required for Visual Studio use of the generator |
| ASP.NET Core (controllers, minimal APIs, runtime model binding) | ✅ | `samples/MultitonEnums.WebApi.Samples`, `samples/MultitonEnums.Blazor.Samples` |
| Entity Framework Core 10 | ✅ | `samples/MultitonEnums.EfGridify.Samples`; one `HasConversion` line per property |
| Gridify 2.20.0 | ✅ | the generated `[TypeConverter]` makes the default mapper find the property |
| Blazor (static SSR) | ✅ | `samples/MultitonEnums.Blazor.Samples` |

The library has **no dependency outside the BCL** (no NuGet packages), so it does not constrain your
dependency graph. It ships as the `MultitonEnums` package (`0.1.0`, `lib/net10.0`); the generator is the
separate `MultitonEnums.Generators` package (`analyzers/dotnet/cs`). Both are packed by CI and published
through `.github/workflows/release.yml` on a `v*` tag; until the first NuGet.org publish, install them from
a local folder feed or use a project reference — both routes are below.

## Add it to your project

**Option A — packages.** Pack the repository, then add both packages from the local folder feed:

```powershell
dotnet pack src\MultitonEnums\MultitonEnums.csproj --configuration Release --output artifacts
dotnet pack generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj --configuration Release --output artifacts
dotnet add package MultitonEnums --source artifacts
dotnet add package MultitonEnums.Generators --source artifacts
```

`MultitonEnums.Generators` delivers its assembly under `analyzers/dotnet/cs`, so a plain `PackageReference`
is enough — no `OutputItemType`, no runtime reference. Once the package is on NuGet.org, drop the
`--source` argument.

**Option B — project references.**

**1. Reference the library.**

```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
</ItemGroup>
```

**2. Reference the generator as an analyzer** (recommended, otherwise you write `Kind` and `Match`
yourself):

```xml
<ItemGroup>
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```

**3. Declare a type:** `partial` (the generator adds members), `sealed` (recommended: closes the set),
one `public static readonly` field per member with a **constant** `int` value, and a private
constructor.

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

That is the whole contract: the generator then provides `DocumentStatusKind`, `Kind`,
`Match<TResult>` and the two converter attributes. JSON, `?status=Approved` binding and Gridify need no
further configuration; EF needs one mapping line — see the
[EF sample](../samples/MultitonEnums.EfGridify.Samples/README.md).

**4. If you also write exhaustive `switch` over the generated `Kind`,** add `CS8524` to your `NoWarn`:
the compiler always sees "unnamed" enum values, and without the suppression a switch without a discard
arm does not compile. `CA1008` (a zero member) may need the same treatment. Inside the generated file
both are already suppressed with `#pragma`, so nothing is required *for the generator itself*.

Do **not** register members at runtime: the set is closed by design, and a growing set would break
`switch` exhaustiveness and the order of `All`. A dictionary that changes at runtime is a table, not an
`enum`.

## Build

The library builds with the repository root settings (`Directory.Build.props`): `net10.0`, nullable
enabled, `AnalysisMode=All`, warnings-as-errors, XML documentation generated. Build it from the
repository root:

```powershell
dotnet build src\MultitonEnums\MultitonEnums.csproj
```

Tests for the base type, the converters and the generated members live in
[`../tests/MultitonEnums.Tests`](../tests/MultitonEnums.Tests) — see the [root README](../README.md)
for how to run them in this environment.
