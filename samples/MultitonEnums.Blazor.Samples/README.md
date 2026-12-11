# Blazor TODO board: localized multiton (entity + WebApi + Gridify)

**[English](README.md) · [Українська](README.ua.md)** · [← Root README](../../README.md)

A task board that puts everything together: an in-memory entity store (`TodoTask`), a JSON API on
controllers, Gridify filtering/ordering/paging, and a Blazor page with an EN/UA switch — no database, no
JavaScript.

The point of the sample is the requirement that a **field's value depends on the user's locale**, and so
do **filtering and sorting** of that field, while a second localized field (`Description`) is
**search-only**:

| Requirement | Where it lives |
|---|---|
| the value of the field is localized | `TodoStatus.Title` / `TodoPriority.Title` (`LocalizedText`), returned as `statusTitle`, `priorityTitle` |
| sorting depends on the locale | `orderBy=status` maps to the localized title and runs under the request culture's collation |
| filtering depends on the locale | the Gridify mapper is rebuilt per culture, so `status=Виконано` matches only in `uk` |
| a localized `Description`, search only | `TodoStatus.Description`, mapped as `statusDescription` with no sort key |

```
multiton-enum/samples/MultitonEnums.Blazor.Samples/
├── Domain/          TodoStatus, TodoPriority (multitons), LocalizedText, Cultures, UiStrings
├── Data/            TodoTask entity, InMemoryTodoStore (shape of a DbSet)
├── Contracts/       DTOs of the API
├── Query/           TodoQueryService — the per-culture Gridify mapper
├── Controllers/     TasksController (read), TaskCommandsController (write)
├── Endpoints/       BoardEndpoints — HTML-form POSTs of the server-rendered page
├── Client/          CultureState, CultureLinks, TasksApiClient
├── Components/      App, Routes, MainLayout, Home, TaskTable (Razor, static SSR)
├── BlazorHost.cs    composition root (build without running, so tests can host it)
└── wwwroot/app.css
```

## The multiton type

```csharp
// Domain/TodoStatus.cs — the generator adds TodoStatusKind, Kind, Match,
// [TypeConverter] and [JsonConverter]; the type declares only its members.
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

`TodoPriority` is the same shape with one localized field (`Low`, `Normal`, `High`, `Urgent`).

The localization type is deliberately trivial — the sample is about the pattern, not about resx:

```csharp
// Domain/LocalizedText.cs — every culture other than Ukrainian falls back to English.
public sealed record LocalizedText(string English, string Ukrainian)
{
    public string Get(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName == Cultures.Ukrainian ? Ukrainian : English;
}
```

## How the class is used

### 1. The value that travels to the client is the localized one

```csharp
// Contracts/TodoContracts.cs
public static TodoTaskDto From(TodoTask task, CultureInfo culture) => new(
    task.Id,
    task.Title,
    task.Description,
    task.Status.Name,                     // stable identity: "Done"
    task.Status.Title.Get(culture),        // localized value: "Done" / "Виконано"
    task.Status.Description.Get(culture),  // localized description
    task.Priority.Name,
    task.Priority.Title.Get(culture),
    task.DueDate,
    task.CreatedAt);
```

`name` keeps the contract stable (it is what round-trips through the generated converters), while
`title` is what the user must see. Both are in the payload, so the client never has to localize.

### 2. The Gridify mapper is rebuilt for the requested culture

```csharp
// Query/TodoQueryService.cs — the mapping is the whole localization of filter and sort.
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

Note what is **not** there: no map from `status` to `TodoStatus.Value`, and no map for sorting by
`statusDescription`. The filter therefore matches the visible text, and the description is search-only by
construction.

### 3. Ordering needs the request culture as the ambient culture

```csharp
var mapper = CreateMapper(resolvedCulture);

// LINQ to Objects orders strings with the ambient culture, so the requested culture must be
// current while the query runs; otherwise "orderBy=status" would use the server's culture.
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

`Comparer<string>.Default` (used by LINQ to Objects over `string`) reads `CultureInfo.CurrentCulture`, so
`orderBy=status` sorts `Виконано · Заблоковано · Нове · У роботі` under `uk` and
`Blocked · Done · In progress · New` under `en` — the same eight rows, two different orders.

### 4. The generated `Match` drives the state machine

```csharp
// Controllers/TaskCommandsController.cs — a new status member breaks the build here.
var next = task.Status.Match(
    _ => TodoStatus.InProgress,   // New
    _ => TodoStatus.Done,         // InProgress
    _ => TodoStatus.InProgress,   // Blocked
    _ => TodoStatus.Done);        // Done
```

### 5. The closed set fills the dropdowns

```csharp
// Contracts/TodoContracts.cs — enum-like enumeration of the whole set, localized once per request.
public static TodoOptionsDto From(CultureInfo culture) => new(
    TodoStatus.All.Select(status => TodoOptionDto.From(status, culture)).ToList(),
    TodoPriority.All.Select(priority => TodoOptionDto.From(priority, culture)).ToList());
```

### 6. Parsing a value that came from an HTML form

```csharp
// Endpoints/BoardEndpoints.cs — the form posts the member name, the base type resolves it.
var status = TodoStatus.TryFromName(form["status"].ToString(), out var parsedStatus)
    ? parsedStatus
    : TodoStatus.New;
```

## Verified behaviour

The API answers in the negotiated culture (`?culture=…`, a cookie or `Accept-Language`; `en` is the
default). Checked live against the running sample:

| Request | Result |
|---|---|
| `GET /api/tasks?culture=en&orderBy=status` | `Blocked · Blocked · Done · Done · In progress · …` |
| `GET /api/tasks?culture=uk&orderBy=status` | `Виконано · Виконано · Заблоковано · Заблоковано · Нове · …` |
| `GET /api/tasks?culture=en&filter=status=Done` | 2 rows |
| `GET /api/tasks?culture=uk&filter=status=Done` | 0 rows — the visible value is `Виконано` |
| `GET /api/tasks?culture=uk&filter=status=Виконано` | 2 rows |
| `GET /api/tasks?culture=en&filter=statusDescription=*depend` | 2 rows, `Blocked` |
| `GET /api/tasks?culture=uk&filter=statusDescription=*залежн` | 2 rows, `Заблоковано` |
| `GET /api/tasks?culture=uk&filter=statusDescription=залежн` | 0 rows — `*` is required for contains |
| `GET /`, `GET /?culture=uk` | `<html lang="en">` / `<html lang="uk">`, "Task board" / "Дошка задач" |
| `GET /api/tasks/options?culture=uk` | 4 statuses and 4 priorities with Ukrainian `title`/`description` |

Sorting is available for `status`, `priority`, `title`, `dueDate`, `createdAt`; `statusDescription` is not
a sort key on purpose. The board page whitelists the sort values it accepts (`SortKeys`), so a hand-edited
`?sort=` cannot reach the mapping.

## Run

```powershell
dotnet run --project samples\MultitonEnums.Blazor.Samples\MultitonEnums.Blazor.Samples.csproj
```

| URL | What |
|---|---|
| `http://127.0.0.1:5099/` | the board in English |
| `http://127.0.0.1:5099/?culture=uk` | the board in Ukrainian |
| `http://127.0.0.1:5099/api/tasks?culture=uk&orderBy=status` | the JSON API |
| `http://127.0.0.1:5099/api/tasks/options?culture=uk` | localized vocabularies |

The EN/UA links in the header keep the current query parameters (`Client/CultureLinks.cs` manipulates the
query string only; the actual switch is the `?culture=` parameter read by `UseRequestLocalization`).

## Page mechanics (no JavaScript)

`RequiresAspNetWebAssets=false` in the csproj forces **static server rendering**: the page is rendered
once per request and the browser talks to the server through plain HTML forms.

| Form | Endpoint | Effect |
|---|---|---|
| filter/search/sort | `GET /` (query string) | calls the JSON API through `TasksApiClient` with the selected culture |
| create | `POST /board/create` | adds a task, redirects back to the filter that was active |
| change status | `POST /board/status` | sets the selected member of the closed set |
| advance | `POST /board/advance` | the `Match` transition |
| delete | `POST /board/delete` | removes the task |

`BoardEndpoints` reads the form manually instead of using `[FromForm]` (minimal-API form binding enables
antiforgery validation and the sample posts from plain HTML forms) and accepts a `returnUrl` only when it
is a single-slash local URL. A production board should add an antiforgery token and validate it.

Why the switch exists: this offline machine has no `Microsoft.AspNetCore.App.Internal.Assets` package,
which ships the framework static web assets (`_framework/blazor.web.js`). With network access remove the
property, add `.AddInteractiveServerRenderMode()` next to `AddRazorComponents()` and put
`@rendermode="InteractiveServer"` on the page — the same components then run as interactive Blazor Server.
Everything localized in this sample is server-side, so the move changes nothing about the multiton code.

## Tests

`../../tests/MultitonEnums.Blazor.Tests` hosts the app on a random port with real Kestrel
(`BoardSession`) and asserts the behaviour above: 12 API facts, 9 page facts, 4 localization facts. The
HTML is parsed manually (`BoardHtml`) and entity-decoded, because the Ukrainian text arrives as numeric
entities.

```powershell
dotnet run --project tools\MultitonEnums.TestRunner\MultitonEnums.TestRunner.csproj
```

## Limits

- **In memory.** The store is seeded with eight tasks at startup and resets on restart; there is no
  persistence and no concurrency control.
- **Two cultures.** `LocalizedText` holds exactly `en` and `uk`; every other culture falls back to English.
  A real application would use `IStringLocalizer`/resx and keep `Title`/`Description` keys instead of
  literal texts.
- **Culture and ordering.** The ambient-culture trick is what makes `orderBy=status` follow the request
  culture; if you move the query to EF Core, the database collation decides instead and the mapper must
  stay on the localized expression, not on the enum.
- **No authentication.** Every endpoint, including `POST /board/delete`, is anonymous.
