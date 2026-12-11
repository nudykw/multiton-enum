# Entity Framework Core + Gridify sample

**[English](README.md) · [Українська](README.ua.md)** · [← Root README](../../README.md)

## What this sample shows

A `Document` entity stores its state as a `DocumentStatus` multiton instead of an `enum`. The
property is mapped through a value converter, so the column holds the member's `int` `Value`, and
Gridify filters and orders by it with its default mapper — no `AddMap`. Every query is printed with
`ToQueryString()`: no database server, no Docker.

- EF Core entity with a multiton property (`Document.Status`).
- The value converter: `DocumentStatus` ⇄ `int`, back through `DocumentStatus.FromValue`.
- Gridify filtering (`status=Approved`, `status=2`) and ordering (`orderBy=status`) without a mapper.
- Real SQL printed by `ToQueryString()`.

## The multiton type

```csharp
// The generator adds DocumentStatusKind, Kind, Match and the [TypeConverter] attribute.
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft));
    public static readonly DocumentStatus Approved = new(2, nameof(Approved));
    public static readonly DocumentStatus Rejected = new(3, nameof(Rejected));

    private DocumentStatus(int value, string name) : base(value, name)
    {
    }
}
```

The source generator adds `DocumentStatusKind`, the `Kind` property, `Match<TResult>()`,
`[TypeConverter]` and `[JsonConverter]`, so none of that is written by hand.

## Entity and mapping

```csharp
public sealed class Document
{
    public int Id { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
}
```

```csharp
var document = modelBuilder.Entity<Document>();

var statusComparer = new ValueComparer<DocumentStatus>(
    static (left, right) => left == right,
    static status => status.GetHashCode(),
    static status => status);

document.Property(entity => entity.Status)
    .HasConversion(status => status.Value, value => DocumentStatus.FromValue(value))
    .IsRequired()
    .Metadata.SetValueComparer(statusComparer);
```

The `ValueComparer` is needed because EF compares the CLR values it tracks, and here that value is an
instance: EF must know two members are equal when their `Value` is equal, and how to snapshot it.

## How the class is used

Compare with a member — EF turns it into the stored `Value`:
```csharp
var approved = context.Documents
    .Where(document => document.Status == DocumentStatus.Approved)
    .ToQueryString();
```

Order by the multiton property (`ORDER BY d."Status"`):
```csharp
var ordered = context.Documents
    .OrderBy(document => document.Status)
    .ToQueryString();
```

Gridify without a mapper — the generated `[TypeConverter]` converts `"Approved"`; `status=2` works too:
```csharp
context.Documents.ApplyFiltering("status=Approved").ToQueryString();
context.Documents.ApplyFiltering("status=2").ToQueryString();
context.Documents.ApplyOrdering("status").ToQueryString();
```

A custom key through an explicit mapper, when the API name must differ from the property name:
```csharp
var mapper = new GridifyMapper<Document>().AddMap("state", document => document.Status);
context.Documents.ApplyFiltering("state=Approved", mapper).ToQueryString();
```

JSON works with no options (the generated `[JsonConverter]`); the member is its `Name`:
```csharp
var json = JsonSerializer.Serialize(DocumentStatus.Approved);       // "Approved"
var status = JsonSerializer.Deserialize<DocumentStatus>(json);      // DocumentStatus.Approved
```

## Run

```powershell
dotnet run --project samples\MultitonEnums.EfGridify.Samples\MultitonEnums.EfGridify.Samples.csproj
```

```text

1. TypeConverter: query string and Gridify value conversion
-----------------------------------------------------------
  CanConvertFrom(string)          : True
  ConvertFrom("Approved")         : Approved

2. EF Core: entity property with a value converter (SQL from ToQueryString, no server needed)
---------------------------------------------------------------------------------------------
  WHERE status == Approved    : SELECT d."Id", d."Status" FROM "Documents" AS d WHERE d."Status" = 2
  ORDER BY status             : SELECT d."Id", d."Status" FROM "Documents" AS d ORDER BY d."Status"

3. Gridify: default mapper works, no AddMap required
----------------------------------------------------
  filter status=Approved      : SELECT d."Id", d."Status" FROM "Documents" AS d WHERE d."Status" = 2
  filter status=2             : SELECT d."Id", d."Status" FROM "Documents" AS d WHERE d."Status" = 2
  orderBy=status              : SELECT d."Id", d."Status" FROM "Documents" AS d ORDER BY d."Status"
  custom key via explicit mapper: SELECT d."Id", d."Status" FROM "Documents" AS d WHERE d."Status" = 2

4. WebApi: JSON needs no options (generated [JsonConverter] attribute)
----------------------------------------------------------------------
  "Approved" -> Approved
```

## Adding it to your own project

```xml
<ItemGroup>
    <PackageReference Include="Gridify" />
</ItemGroup>

<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```

The generated `[TypeConverter]` is what makes the default Gridify mapper find the property: Gridify
asks it to turn `"Approved"` into a `DocumentStatus`.

## Limits

- EF does not translate `x.Status.Value == 2` — compare with the member instead.
- `Value` must equal the number already stored in the database: the converter writes `status.Value`.
- A member declared with a derived type (`CriticalPriority`) must stay off the API surface: the
  converter of the base type returns the base type.
