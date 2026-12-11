# Консольний приклад: уся поверхня за один запуск
**[English](README.md) · [Українська](README.ua.md)** · [← Головний README](../../README.ua.md)

## Що показує цей приклад
`MultitonEnums.Samples` — це екскурсія бібліотекою без усього зайвого: без ASP.NET, без EF Core, без бази даних, без Docker. Один консольний запуск друкує члени, парсинг, рівність і порядок, усі варіанти `switch`, JSON, похідний тип члена та блок розширення C# 14.

## Тип-мультитон
`DocumentStatus` — закрита множина: три члени, два додаткові поля й приватний конструктор, тож ніщо поза класом не може додати члена.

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

Генератор додає `DocumentStatusKind`, `Kind`, `Match<TResult>`, `[TypeConverter]` і `[JsonConverter]`; сам тип оголошує лише свої члени.

## Базовий тип одним поглядом
| Член | Що це дає |
|---|---|
| `Value`, `Name` | стабільний `int` id та унікальна назва; `ToString()` і JSON повертають `Name` |
| `All` | члени в порядку оголошення, той самий масив на кожен виклик |
| `FromValue` / `TryFromValue` / `FromName` / `TryFromName` | пошук за значенням або назвою; назви — ordinal і чутливі до регістру |
| `==`, `!=`, `<`, `<=`, `>`, `>=` | рівність і порядок за `Value` |
| `ToString()` | повертає `Name` |

## Як користуватися класом
**Перелік членів.** `All` повертає самі члени, тож додаткові поля йдуть разом із ними.
```csharp
foreach (var status in DocumentStatus.All)
    Console.WriteLine($"{status.Name}: {status.DisplayName}, terminal={status.IsTerminal}");
```
**Парсинг.** `FromName` і `FromValue` повертають члена; пара `Try…` повертає `false` замість винятку.
```csharp
var approved = DocumentStatus.FromName("Approved");           // the member
var rejected = DocumentStatus.FromValue(3);                   // the member
var caseMiss = DocumentStatus.TryFromName("approved", out _); // false: case-sensitive
var unknown = DocumentStatus.TryFromValue(99, out _);         // false: no such value
```
**Рівність і порядок.** `==` та оператори порівняння порівнюють `Value`; `Order()` сортує за `Value`.
```csharp
var same = DocumentStatus.Approved == DocumentStatus.FromValue(2);  // true
var before = DocumentStatus.Draft < DocumentStatus.Approved;        // true
var sorted = new[] { DocumentStatus.Rejected, DocumentStatus.Draft, DocumentStatus.Approved }.Order();  // Draft, Approved, Rejected
```
**`switch` за `Value`, за `Kind` і `Match`.** `switch (status.Value)` не перевіряє вичерпність, тож discard-арм обов'язковий. Згенерований `Kind` не потребує discard-арма, а новий член ламає збірку з `CS8509`; `Match` бере один обробник на члена, тож новий член ламає кожен виклик із `CS7036`.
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
**`switch` із `when`-умовами по членах.** Без згенерованого enum `switch` на рівні членів — це ланцюжок `when` із discard-армом; компілятор не може довести його вичерпність.
```csharp
static string Describe(DocumentStatus status) => status switch
{
    var s when s == DocumentStatus.Draft => "draft",
    var s when s == DocumentStatus.Approved => "approved",
    var s when s == DocumentStatus.Rejected => "rejected",
    _ => throw new UnreachableException($"Unhandled status '{status}'.")
};
```
**JSON без налаштування.** Згенерований `[JsonConverter]` забезпечує обидва напрямки без опцій; `SampleJson.Options` додає явну реєстрацію `MultitonEnumJsonConverterFactory` і дає той самий результат.
```csharp
var json = JsonSerializer.Serialize(DocumentStatus.Approved);                              // "Approved"
var back = JsonSerializer.Deserialize<DocumentStatus>("2");                               // Approved, same instance
var explicitJson = JsonSerializer.Serialize(DocumentStatus.Rejected, SampleJson.Options); // "Rejected"
```
**Член із похідним типом.** База може лишатися відкритою: `Priority.Critical` — це `CriticalPriority` з власним полем `EscalationMinutes`, а `Priority.FromValue(30) is CriticalPriority` — `true`.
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
**Блок розширення C# 14.** `IsInitial` — це властивість-розширення, побудована на звичайній рівності членів.
```csharp
internal static class DocumentStatusExtensions
{
    extension(DocumentStatus status)
    {
        public bool IsInitial => status == DocumentStatus.Draft;
    }
}
```
## Запуск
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
## Додавання у власний проєкт
```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```
Без посилання на генератор доведеться написати `Kind` і `Match<TResult>` самостійно.

## Обмеження
- `case DocumentStatus.Approved:` неможливий: патерн потребує compile-time константи, тож компілятор повідомляє `CS9135`.
- Реєстрація нових членів під час роботи навмисно не підтримується: вона зламала б вичерпний `switch` і порядок оголошення `All`.
- Член, оголошений похідним типом, серіалізується стандартним JSON-контрактом; оголошуйте такі властивості базовим типом (`Priority`, а не `CriticalPriority`).
