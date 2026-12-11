# Приклад ASP.NET Core Web API

**[English](README.md) · [Українська](README.ua.md)** · [← Головний README](../../README.ua.md)

## Що демонструє цей приклад

Малий API на контролерах навколо типу-мультитона `DocumentStatus`: він прив’язується з рядка
запиту, серіалізується як назва, фільтрується й сортується в Gridify і далі підтримує вичерпну
поведінку для кожного члена в C#.

- Значення мультитона передається по HTTP як назва: `"Approved"` у JSON, `status=Approved` у запиті.
- Прив’язка моделі відбувається через згенерований `[TypeConverter]`, без власного model binder.
- JSON — через згенерований `[JsonConverter]`, без реєстрації в `JsonSerializerOptions`.
- `Match` дає один обробник на кожного члена, тож компілятор перевіряє, що кожного оброблено.
- Gridify фільтрує й сортує за властивістю `Status` напряму — за назвою або числом.
- Сховище `IQueryable` у пам’яті замінює базу даних, тож приклад працює без неї.

## Тип-мультитон

`DocumentStatus` — закрита множина з трьох звичайних об’єктів, кожен має `Value` і `Name`.

```csharp
// The generator adds DocumentStatusKind, Kind, Match, [TypeConverter] and [JsonConverter].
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

Генератор створює `DocumentStatusKind`, `Kind`, вичерпний `Match<TResult>` і атрибути `[TypeConverter]` / `[JsonConverter]`.

## Як використовується клас

**Прив’язка з рядка запиту.** Параметр — сам `DocumentStatus`:

```csharp
[HttpGet("by-status")]
public ActionResult<IReadOnlyList<DocumentDto>> GetByStatus([FromQuery] DocumentStatus status) =>
    Ok(store.Query.Where(document => document.Status == status).Select(DocumentDto.From).ToList());
```

Згенерований `[TypeConverter]` перетворює `?status=2` через `FromValue`, а `?status=Approved` через `FromName`.

**Прив’язка JSON.** `CreateDocumentRequest` оголошує `DocumentStatus Status`:

```csharp
[HttpPost]
public ActionResult<DocumentDto> Create([FromBody] CreateDocumentRequest request)
```

Тіло `{"title":"Live","status":"Approved"}` прив’язується за назвою; число теж працює
(`{"title":"Live numeric","status":2}` зберіг той самий член), а відповіді завжди повертають назву.

**Gridify.** Після перевірок на порожні значення дія передає значення рядка запиту без змін у Gridify:

```csharp
query = query.ApplyFiltering(filter);
query = query.ApplyOrdering(orderBy);
```

Gridify розв’язує `status` через той самий `[TypeConverter]`, тож назва, число й `?orderBy=status` узгоджуються.

**Вичерпний `Match`.**

```csharp
return Ok(document.Status.Match(
    _ => DraftActions,
    _ => ApprovedActions,
    _ => RejectedActions));
```

Згенерований `Match` має один делегат на члена і жодної гілки за замовчуванням: новий член ламає
збірку, доки його не оброблять.

**Перелік усієї множини в стилі enum.**

```csharp
[HttpGet("/statuses")]
public ActionResult<IReadOnlyList<StatusView>> GetStatuses() =>
    Ok(DocumentStatus.All.Select(status => new StatusView(status.Value, status.Name)).ToList());
```

`All` — це закрита множина в порядку оголошення; `GET /statuses` проєктує її в пари значення/назва.

## Запуск

```powershell
dotnet run --project samples\MultitonEnums.WebApi.Samples\MultitonEnums.WebApi.Samples.csproj --urls http://127.0.0.1:5187
```

Сховище стартує з одним документом на кожен статус; наведені нижче відповіді реальні. З іншого термінала:

```powershell
Invoke-WebRequest -Uri http://127.0.0.1:5187/ -UseBasicParsing
Invoke-WebRequest -Uri 'http://127.0.0.1:5187/documents?filter=status=Approved' -UseBasicParsing
Invoke-WebRequest -Uri 'http://127.0.0.1:5187/documents?filter=status=2' -UseBasicParsing
Invoke-WebRequest -Uri http://127.0.0.1:5187/documents/by-status?status=2 -UseBasicParsing
Invoke-WebRequest -Uri http://127.0.0.1:5187/documents/1/actions -UseBasicParsing
Invoke-WebRequest -Uri http://127.0.0.1:5187/statuses -UseBasicParsing
Invoke-WebRequest -Uri http://127.0.0.1:5187/documents -Method Post -ContentType application/json -Body '{"title":"Live","status":"Approved"}' -UseBasicParsing
```

```
GET /                                          200 OK
{"service":"multiton-enum WebApi sample","statuses":["Draft","Approved","Rejected"]}
GET /documents?filter=status=Approved          200 OK
[{"id":2,"title":"Approved document","status":"Approved"}]
GET /documents?filter=status=2                 200 OK
[{"id":2,"title":"Approved document","status":"Approved"}]
GET /documents/by-status?status=2              200 OK
[{"id":2,"title":"Approved document","status":"Approved"}]
GET /documents/1/actions                       200 OK
["edit","submit"]
GET /statuses                                  200 OK
[{"value":1,"name":"Draft"},{"value":2,"name":"Approved"},{"value":3,"name":"Rejected"}]
POST /documents                                201 Created
{"id":4,"title":"Live","status":"Approved"}
```

Початкові документи займають id 1–3, тож `POST` повертає id 4. Зупиніть сервер через Ctrl+C і
перевірте `Get-NetTCPConnection -LocalPort 5187 -State Listen`: якщо вивід порожній, порт вільний.

## Додавання у власний проєкт

```xml
<PackageReference Include="Gridify" />

<ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
<ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

Додавайте `Gridify`, лише якщо використовуєте фільтри чи сортування, як у цьому прикладі. Перше
посилання — це бібліотека; генератор має бути аналізатором із `ReferenceOutputAssembly="false"` і не
завантажуватися під час виконання. Реєстрація конвертера в `JsonSerializerOptions` і власний model
binder не потрібні.

## Хостинг у тестах

```csharp
builder.Services.AddControllers().AddApplicationPart(typeof(ApiHost).Assembly);
```

`ApiHost.Build` повертає застосунок без запуску, тож тести стартують його на випадковому порту. MVC
за замовчуванням знаходить контролери лише в entry assembly, тож тестовому процесу потрібно явно
додати збірку прикладу.

## Обмеження

- Немає збереження: `InMemoryDocuments` тримає стан у списку, тож усе скидається після перезапуску.
- `Value` має лишатися стабільним після збереження: це ідентичність для `FromValue`, числових
  фільтрів і стовпців бази даних.
- Член, оголошений похідним типом, має лишатися поза поверхнею API: конвертер повертає базовий
  тип.
