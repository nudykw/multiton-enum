# Приклад Entity Framework Core + Gridify

**[English](README.md) · [Українська](README.ua.md)** · [← Головний README](../../README.ua.md)

## Що показує цей приклад

Сутність `Document` зберігає свій стан як мультитон `DocumentStatus`, а не `enum`. Властивість
мапиться через конвертер значень, тому в колонку потрапляє `int` `Value` члена, а Gridify фільтрує
та сортує за нею стандартним мапером — без `AddMap`. Кожен запит друкується через `ToQueryString()`:
без сервера бази даних і без Docker.

- Сутність EF Core з властивістю-мультитоном (`Document.Status`).
- Конвертер значень: `DocumentStatus` ⇄ `int`, назад через `DocumentStatus.FromValue`.
- Фільтрація Gridify (`status=Approved`, `status=2`) і сортування (`orderBy=status`) без мапера.
- Справжній SQL, надрукований `ToQueryString()`.

## Тип-мультитон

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

Генератор коду додає `DocumentStatusKind`, властивість `Kind`, `Match<TResult>()`, `[TypeConverter]`
і `[JsonConverter]`, тож нічого з цього не пишеться вручну.

## Сутність і мапінг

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

`ValueComparer` потрібен тому, що EF порівнює значення CLR, які відстежує, а тут це екземпляр: EF
має знати, що два члени рівні, коли рівні їхні `Value`, і як знімати знімок для відстеження змін.

## Як використовується клас

Порівняння з членом — EF перетворює його на збережений `Value`:
```csharp
var approved = context.Documents
    .Where(document => document.Status == DocumentStatus.Approved)
    .ToQueryString();
```

Сортування за властивістю-мультитоном (`ORDER BY d."Status"`):
```csharp
var ordered = context.Documents
    .OrderBy(document => document.Status)
    .ToQueryString();
```

Gridify без мапера — згенерований `[TypeConverter]` перетворює `"Approved"`; `status=2` теж працює:
```csharp
context.Documents.ApplyFiltering("status=Approved").ToQueryString();
context.Documents.ApplyFiltering("status=2").ToQueryString();
context.Documents.ApplyOrdering("status").ToQueryString();
```

Власний ключ через явний мапер, коли ім'я в API має відрізнятися від імені властивості:
```csharp
var mapper = new GridifyMapper<Document>().AddMap("state", document => document.Status);
context.Documents.ApplyFiltering("state=Approved", mapper).ToQueryString();
```

JSON працює без налаштувань (згенерований `[JsonConverter]`); член — це його `Name`:
```csharp
var json = JsonSerializer.Serialize(DocumentStatus.Approved);       // "Approved"
var status = JsonSerializer.Deserialize<DocumentStatus>(json);      // DocumentStatus.Approved
```

## Запуск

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

## Додавання до власного проєкту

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

Згенерований `[TypeConverter]` — це те, завдяки чому стандартний мапер Gridify знаходить
властивість: Gridify просить його перетворити `"Approved"` на `DocumentStatus`.

## Обмеження

- EF не перекладає `x.Status.Value == 2` — порівнюйте з членом.
- `Value` має дорівнювати числу, яке вже зберігається в базі: конвертер записує `status.Value`.
- Член, оголошений похідним типом (`CriticalPriority`), має залишатися поза поверхнею API:
  конвертер базового типу повертає базовий тип.
