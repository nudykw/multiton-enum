# Blazor-дошка задач: локалізований мультитон (entity + WebApi + Gridify)

**[English](README.md) · [Українська](README.ua.md)** · [← Головний README](../../README.ua.md)

Дошка задач, у якій зібрано все: in-memory entity-сховище (`TodoTask`), JSON API на контролерах,
фільтрація/сортування/пагінація Gridify і Blazor-сторінка з перемикачем EN/UA — без БД і без
JavaScript.

Сенс семпла — вимога, щоб **значення поля залежало від локалі користувача**, і щоб від локалі залежали
також **фільтрація та сортування** цього поля, а друге локалізоване поле (`Description`) було
**лише для пошуку**:

| Вимога | Де живе |
|---|---|
| значення поля локалізоване | `TodoStatus.Title` / `TodoPriority.Title` (`LocalizedText`), віддаються як `statusTitle`, `priorityTitle` |
| сортування залежить від локалі | `orderBy=status` мапиться на локалізований заголовок і виконується з колацією культури запиту |
| фільтрація залежить від локалі | Gridify-мапер перебудовується під культуру, тому `status=Виконано` матчиться лише в `uk` |
| локалізований `Description`, лише пошук | `TodoStatus.Description`, мапиться як `statusDescription`, ключа сортування не має |

```
multiton-enum/samples/MultitonEnums.Blazor.Samples/
├── Domain/          TodoStatus, TodoPriority (мультитони), LocalizedText, Cultures, UiStrings
├── Data/            сутність TodoTask, InMemoryTodoStore (форма DbSet)
├── Contracts/       DTO API
├── Query/           TodoQueryService — Gridify-мапер під культуру
├── Controllers/     TasksController (читання), TaskCommandsController (запис)
├── Endpoints/       BoardEndpoints — POST-и HTML-форм серверної сторінки
├── Client/          CultureState, CultureLinks, TasksApiClient
├── Components/      App, Routes, MainLayout, Home, TaskTable (Razor, статичний SSR)
├── BlazorHost.cs    composition root (збирає застосунок, не запускаючи, щоб тести могли його хостити)
└── wwwroot/app.css
```

## Тип мультитона

```csharp
// Domain/TodoStatus.cs — генератор додає TodoStatusKind, Kind, Match,
// [TypeConverter] і [JsonConverter]; тип оголошує лише свої члени.
public sealed partial class TodoStatus : MultitonEnum<TodoStatus>
{
    public static readonly TodoStatus New = new(
        1,
        nameof(New),
        new LocalizedText("New", "Нове"),
        new LocalizedText("Captured, but work has not started yet.", "Задачу зафіксовано, але роботу ще не розпочато."));

    public static readonly TodoStatus InProgress = new(
        2,
        nameof(InProgress),
        new LocalizedText("In progress", "У роботі"),
        new LocalizedText("Work has started and is still running.", "Роботу розпочато, вона триває."));

    public static readonly TodoStatus Blocked = new(
        3,
        nameof(Blocked),
        new LocalizedText("Blocked", "Заблоковано"),
        new LocalizedText("Waiting on a dependency or a decision.", "Очікує на залежність або рішення."));

    public static readonly TodoStatus Done = new(
        4,
        nameof(Done),
        new LocalizedText("Done", "Виконано"),
        new LocalizedText("Completed and verified.", "Виконано та перевірено."));

    private TodoStatus(int value, string name, LocalizedText title, LocalizedText description) : base(value, name)
    {
        Title = title;
        Description = description;
    }

    /// <summary>Gets the localized display value of the field.</summary>
    public LocalizedText Title { get; }

    /// <summary>Gets the localized description of the value; the sample only searches it.</summary>
    public LocalizedText Description { get; }
}
```

`TodoPriority` — такої ж форми з одним локалізованим полем (`Low`, `Normal`, `High`, `Urgent`).

Тип локалізації навмисно тривіальний — семпл про патерн, а не про resx:

```csharp
// Domain/LocalizedText.cs — будь-яка культура, крім української, відкочується на англійську.
public sealed record LocalizedText(string English, string Ukrainian)
{
    public string Get(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == Cultures.Ukrainian ? Ukrainian : English;
}
```

## Як застосовується наш клас

### 1. На клієнт їде локалізоване значення

```csharp
// Contracts/TodoContracts.cs
public static TodoTaskDto From(TodoTask task, CultureInfo culture) => new(
    task.Id,
    task.Title,
    task.Description,
    task.Status.Name,                     // стабільна ідентичність: "Done"
    task.Status.Title.Get(culture),        // локалізоване значення: "Done" / "Виконано"
    task.Status.Description.Get(culture),  // локалізований опис
    task.Priority.Name,
    task.Priority.Title.Get(culture),
    task.DueDate,
    task.CreatedAt);
```

`name` тримає контракт стабільним (саме він ходить туди-сюди через згенеровані конвертери), а `title` —
те, що мусить побачити користувач. Обидва є в payload, тож клієнту локалізувати нічого.

### 2. Gridify-мапер перебудовується під культуру запиту

```csharp
// Query/TodoQueryService.cs — мапінг і є вся локалізація фільтра й сортування.
private static GridifyMapper<TodoTask> CreateMapper(CultureInfo culture)
{
    var mapper = new GridifyMapper<TodoTask>(autoGenerateMappings: false);

    mapper.AddMap("title", task => task.Title, caseInsensitive: true);
    mapper.AddMap("description", task => task.Description, caseInsensitive: true);
    mapper.AddMap("status", task => task.Status.Title.Get(culture), caseInsensitive: true);
    mapper.AddMap("statusDescription", task => task.Status.Description.Get(culture), caseInsensitive: true);
    mapper.AddMap("priority", task => task.Priority.Title.Get(culture), caseInsensitive: true);
    mapper.AddMap("dueDate", task => task.DueDate);
    mapper.AddMap("createdAt", task => task.CreatedAt);

    return mapper;
}
```

Зверніть увагу, чого тут **немає**: мапінгу `status` на `TodoStatus.Value` і ключа сортування для
`statusDescription`. Тому фільтр матчить видимий текст, а опис за побудовою лише для пошуку.

### 3. Сортуванню потрібна культура запиту як ambient-культура

```csharp
var mapper = CreateMapper(resolvedCulture);

// LINQ to Objects сортує рядки за ambient-культурою, тому під час запиту поточною мусить бути
// культура запиту; інакше "orderBy=status" узяв би культуру сервера.
var previousCulture = CultureInfo.CurrentCulture;
CultureInfo.CurrentCulture = resolvedCulture;

try
{
    var query = store.Query;

    if (!string.IsNullOrWhiteSpace(filter))
    {
        query = query.ApplyFiltering(filter, mapper);
    }

    var totalCount = query.Count();
    var items = query
        .ApplyOrdering(effectiveOrderBy, mapper)
        .ApplyPaging(effectivePage, effectivePageSize)
        .ToList()
        .Select(task => TodoTaskDto.From(task, resolvedCulture))
        .ToList();

    return new TodoTaskPageDto(items, totalCount, effectivePage, effectivePageSize);
}
finally
{
    CultureInfo.CurrentCulture = previousCulture;
}
```

`Comparer<string>.Default` (його використовує LINQ to Objects над `string`) читає
`CultureInfo.CurrentCulture`, тож `orderBy=status` сортує `Виконано · Заблоковано · Нове · У роботі` в
`uk` і `Blocked · Done · In progress · New` в `en` — ті самі вісім рядків, два різні порядки.

### 4. Згенерований `Match` керує переходом станів

```csharp
// Controllers/TaskCommandsController.cs — новий член статусу ламає збірку саме тут.
var next = task.Status.Match(
    _ => TodoStatus.InProgress,   // New
    _ => TodoStatus.Done,         // InProgress
    _ => TodoStatus.InProgress,   // Blocked
    _ => TodoStatus.Done);        // Done
```

### 5. Закрита множина наповнює dropdown-и

```csharp
// Contracts/TodoContracts.cs — enum-подібний перелік усієї множини, локалізований раз на запит.
public static TodoOptionsDto From(CultureInfo culture) => new(
    TodoStatus.All.Select(status => TodoOptionDto.From(status, culture)).ToList(),
    TodoPriority.All.Select(priority => TodoOptionDto.From(priority, culture)).ToList());
```

### 6. Парсинг значення, що прийшло з HTML-форми

```csharp
// Endpoints/BoardEndpoints.cs — форма постить ім'я члена, базовий тип його розв'язує.
var status = TodoStatus.TryFromName(form["status"].ToString(), out var parsedStatus)
    ? parsedStatus
    : TodoStatus.New;
```

## Перевірена поведінка

API відповідає в узгодженій культурі (`?culture=…`, cookie або `Accept-Language`; типово `en`).
Перевірено на запущеному семплі:

| Запит | Результат |
|---|---|
| `GET /api/tasks?culture=en&orderBy=status` | `Blocked · Blocked · Done · Done · In progress · …` |
| `GET /api/tasks?culture=uk&orderBy=status` | `Виконано · Виконано · Заблоковано · Заблоковано · Нове · …` |
| `GET /api/tasks?culture=en&filter=status=Done` | 2 рядки |
| `GET /api/tasks?culture=uk&filter=status=Done` | 0 рядків — видиме значення `Виконано` |
| `GET /api/tasks?culture=uk&filter=status=Виконано` | 2 рядки |
| `GET /api/tasks?culture=en&filter=statusDescription=*depend` | 2 рядки, `Blocked` |
| `GET /api/tasks?culture=uk&filter=statusDescription=*залежн` | 2 рядки, `Заблоковано` |
| `GET /api/tasks?culture=uk&filter=statusDescription=залежн` | 0 рядків — для contains потрібен `*` |
| `GET /`, `GET /?culture=uk` | `<html lang="en">` / `<html lang="uk">`, "Task board" / "Дошка задач" |
| `GET /api/tasks/options?culture=uk` | 4 статуси й 4 пріоритети з українськими `title`/`description` |

Сортування доступне для `status`, `priority`, `title`, `dueDate`, `createdAt`; `statusDescription`
навмисно не є ключем сортування. Сторінка дошки білить білий список значень сортування (`SortKeys`),
тож вручну підправлений `?sort=` не дістанеться мапінгу.

## Запуск

```powershell
dotnet run --project samples\MultitonEnums.Blazor.Samples\MultitonEnums.Blazor.Samples.csproj
```

| URL | Що |
|---|---|
| `http://127.0.0.1:5099/` | дошка англійською |
| `http://127.0.0.1:5099/?culture=uk` | дошка українською |
| `http://127.0.0.1:5099/api/tasks?culture=uk&orderBy=status` | JSON API |
| `http://127.0.0.1:5099/api/tasks/options?culture=uk` | локалізовані словники |

Посилання EN/UA в заголовку зберігають поточні параметри запиту (`Client/CultureLinks.cs` працює лише з
рядком запиту; саме перемикання робить параметр `?culture=`, який читає `UseRequestLocalization`).

## Механіка сторінки (без JavaScript)

`RequiresAspNetWebAssets=false` у csproj вмикає **статичний серверний рендеринг**: сторінка
рендериться раз на запит, а браузер спілкується із сервером звичайними HTML-формами.

| Форма | Endpoint | Дія |
|---|---|---|
| фільтр/пошук/сортування | `GET /` (рядок запиту) | викликає JSON API через `TasksApiClient` з обраною культурою |
| створення | `POST /board/create` | додає задачу й повертає на активний фільтр |
| зміна статусу | `POST /board/status` | ставить обраний член закритої множини |
| «Далі» | `POST /board/advance` | перехід через `Match` |
| видалення | `POST /board/delete` | прибирає задачу |

`BoardEndpoints` читає форму вручну замість `[FromForm]` (біндинг форм minimal API вмикає перевірку
antiforgery, а семпл постить звичайними HTML-формами) і приймає `returnUrl` лише коли це локальний URL
з одним слешем. Продакшн-дошці варто додати antiforgery-токен і його перевірку.

Навіщо перемикач: на цій offline-машині немає пакета `Microsoft.AspNetCore.App.Internal.Assets`, який
постачає статичні веб-ресурси фреймворку (`_framework/blazor.web.js`). З мережею приберіть цю
властивість, додайте `.AddInteractiveServerRenderMode()` поряд із `AddRazorComponents()` і
`@rendermode="InteractiveServer"` на сторінці — ті самі компоненти працюватимуть як інтерактивний
Blazor Server. Усе локалізоване в цьому семплі живе на сервері, тож перехід нічого не змінює в коді
мультитона.

## Тести

`../../tests/MultitonEnums.Blazor.Tests` хостить застосунок на випадковому порту з реальним Kestrel
(`BoardSession`) і перевіряє поведінку вище: 12 фактів API, 9 фактів сторінки, 4 факти локалізації. HTML
розбирається вручну (`BoardHtml`) і декодується, бо український текст приходить числовими entity.

```powershell
dotnet run --project tools\MultitonEnums.TestRunner\MultitonEnums.TestRunner.csproj
```

## Межі

- **У пам'яті.** Сховище сідається вісьмома задачами на старті й скидається на рестарті; персистентності
  й контролю конкурентності немає.
- **Дві культури.** `LocalizedText` тримає рівно `en` і `uk`; будь-яка інша культура відкочується на
  англійську. Реальний застосунок узяв би `IStringLocalizer`/resx і тримав би в `Title`/`Description`
  ключі, а не літерали.
- **Культура й сортування.** Ambient-культура — це те, що змушує `orderBy=status` йти за культурою
  запиту; якщо перенести запит в EF Core, вирішуватиме колація БД, а мапер мусить лишатися на
  локалізованому виразі, а не на enum.
- **Автентифікації немає.** Кожен endpoint, включно з `POST /board/delete`, анонімний.
