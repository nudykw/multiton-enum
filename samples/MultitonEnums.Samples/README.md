# Console sample: the whole surface in one run
**[English](README.md) · [Українська](README.ua.md)** · [← Root README](../../README.md)

## What this sample shows
`MultitonEnums.Samples` is the library tour with nothing around it: no ASP.NET, no EF Core, no database, no Docker. One console run prints members, parsing, equality and ordering, every switch style, JSON, a derived member type and a C# 14 extension block.

## The multiton type
`DocumentStatus` is a closed set: three members, two extra fields and a private constructor, so nothing outside the class can add a member.

```csharp
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { DisplayName = "Чернетка" };
    public static readonly DocumentStatus Approved = new(2, nameof(Approved)) { DisplayName = "Затверджено", IsTerminal = true };
    public static readonly DocumentStatus Rejected = new(3, nameof(Rejected)) { DisplayName = "Відхилено", IsTerminal = true };

    private DocumentStatus(int value, string name) : base(value, name) => DisplayName = name;
    public string DisplayName { get; private init; }
    public bool IsTerminal { get; private init; }
}
```

The generator adds `DocumentStatusKind`, `Kind`, `Match<TResult>`, `[TypeConverter]` and `[JsonConverter]`; the type itself declares only its members.

## The base type in one look
| Member | What it gives you |
|---|---|
| `Value`, `Name` | stable `int` id and unique name; `ToString()` and JSON return `Name` |
| `All` | members in declaration order, the same array on every call |
| `FromValue` / `TryFromValue` / `FromName` / `TryFromName` | lookup by value or name; names are ordinal and case-sensitive |
| `==`, `!=`, `<`, `<=`, `>`, `>=` | equality and ordering by `Value` |
| `ToString()` | returns `Name` |

## How the class is used
**Enumerating members.** `All` gives the members themselves, so the extra fields come with them.
```csharp
foreach (var status in DocumentStatus.All)
    Console.WriteLine($"{status.Name}: {status.DisplayName}, terminal={status.IsTerminal}");
```
**Parsing.** `FromName` and `FromValue` return the member; the `Try…` pair returns `false` instead of throwing.
```csharp
var approved = DocumentStatus.FromName("Approved");           // the member
var rejected = DocumentStatus.FromValue(3);                   // the member
var caseMiss = DocumentStatus.TryFromName("approved", out _); // false: case-sensitive
var unknown = DocumentStatus.TryFromValue(99, out _);         // false: no such value
```
**Equality and ordering.** `==` and the relational operators compare `Value`; `Order()` sorts by it.
```csharp
var same = DocumentStatus.Approved == DocumentStatus.FromValue(2);  // true
var before = DocumentStatus.Draft < DocumentStatus.Approved;        // true
var sorted = new[] { DocumentStatus.Rejected, DocumentStatus.Draft, DocumentStatus.Approved }.Order();  // Draft, Approved, Rejected
```
**switch by `Value`, by `Kind`, and `Match`.** `switch (status.Value)` has no exhaustiveness check, so the discard arm is mandatory. The generated `Kind` needs no discard arm and a new member breaks the build with `CS8509`; `Match` takes one handler per member, so a new member breaks every call with `CS7036`.
```csharp
static string DescribeByValue(DocumentStatus status) => status.Value switch
{
    1 => "draft", 2 => "approved", 3 => "rejected",
    _ => throw new ArgumentOutOfRangeException(nameof(status), status.Value, "Unknown status value.")
};
static string DescribeByKind(DocumentStatus status) => status.Kind switch
{
    DocumentStatusKind.Draft => "draft", DocumentStatusKind.Approved => "approved", DocumentStatusKind.Rejected => "rejected"
};
static string DescribeByMatch(DocumentStatus status) => status.Match(
    draft => draft.DisplayName, approved => approved.DisplayName, rejected => rejected.DisplayName);
```
**when-guard switch over members.** Without the generated enum, a member-level switch is a `when` chain with a discard arm — the compiler cannot prove it exhaustive.
```csharp
static string Describe(DocumentStatus status) => status switch
{
    var s when s == DocumentStatus.Draft => "draft",
    var s when s == DocumentStatus.Approved => "approved",
    var s when s == DocumentStatus.Rejected => "rejected",
    _ => throw new UnreachableException($"Unhandled status '{status}'.")
};
```
**JSON without configuration.** The generated `[JsonConverter]` makes both directions work with no options; `SampleJson.Options` adds the explicit `MultitonEnumJsonConverterFactory` registration and gives the same result.
```csharp
var json = JsonSerializer.Serialize(DocumentStatus.Approved);                              // "Approved"
var back = JsonSerializer.Deserialize<DocumentStatus>("2");                               // Approved, same instance
var explicitJson = JsonSerializer.Serialize(DocumentStatus.Rejected, SampleJson.Options); // "Rejected"
```
**A derived member type.** The base can stay open: `Priority.Critical` is a `CriticalPriority` with its own `EscalationMinutes`, and `Priority.FromValue(30) is CriticalPriority` is `true`.
```csharp
public partial class Priority : MultitonEnum<Priority>
{
    public static readonly CriticalPriority Critical = new(30, nameof(Critical), escalationMinutes: 15);
    protected Priority(int value, string name) : base(value, name) { }
}
public sealed class CriticalPriority : Priority
{
    internal CriticalPriority(int value, string name, int escalationMinutes) : base(value, name) => EscalationMinutes = escalationMinutes;
    public int EscalationMinutes { get; }
}
```
**A C# 14 extension block.** `IsInitial` is an extension property over plain member equality.
```csharp
internal static class DocumentStatusExtensions
{
    extension(DocumentStatus status)
    {
        public bool IsInitial => status == DocumentStatus.Draft;
    }
}
```
## Run
```powershell
dotnet run --project samples\MultitonEnums.Samples\MultitonEnums.Samples.csproj
```

```text

1. Members, like enum constants, but objects with extra fields
--------------------------------------------------------------
  Value=1 Name=Draft     DisplayName=Чернетка      IsTerminal=False IsInitial=True
  Value=2 Name=Approved  DisplayName=Затверджено   IsTerminal=True  IsInitial=False
  Value=3 Name=Rejected  DisplayName=Відхилено     IsTerminal=True  IsInitial=False

2. Parse / TryParse
-------------------
  FromName("Approved") == Approved   : True
  FromValue(3) == Rejected         : True
  TryFromName("approved") case-miss : False
  TryFromValue(99) unknown         : False

3. Equality, ordering, operators
--------------------------------
  Approved == FromValue(2)         : True
  Draft < Approved                 : True
  Rejected > Approved              : True
  sorted by Value                  : Draft, Approved, Rejected

4. switch by Value (no compiler check) or by member with when-guards
--------------------------------------------------------------------
  Draft     -> draft    (by value: draft)
  Approved  -> approved (by value: approved)
  Rejected  -> rejected (by value: rejected)

5. JSON needs no configuration (generated [JsonConverter] attribute)
--------------------------------------------------------------------
  "Approved" -> Approved; same instance: True
  "2" -> Approved; same instance: True
  explicit factory registration still works: "Rejected"

6. Derived member with its own fields (open base type)
------------------------------------------------------
  Priority.Critical.EscalationMinutes: 15
  Priority.FromValue(30) is CriticalPriority: True

7. Generated Kind enum (named case labels) and Match (one handler per member)
-----------------------------------------------------------------------------
  Draft     kind switch: draft    match: «Чернетка» — editable
  Approved  kind switch: approved match: «Затверджено» — locked
  Rejected  kind switch: rejected match: «Відхилено» — archived
```
## Adding it to your own project
```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```
Without the generator reference you must write `Kind` and `Match<TResult>` yourself.

## Limits
- `case DocumentStatus.Approved:` is impossible: a pattern needs a compile-time constant, so the compiler reports `CS9135`.
- Registering new members at runtime is not supported on purpose: it would break exhaustive `switch` and the declaration order of `All`.
- A member declared with a derived type is serialized by the default JSON contract; declare such properties as the base type (`Priority`, not `CriticalPriority`).
