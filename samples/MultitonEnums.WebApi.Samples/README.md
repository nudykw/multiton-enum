# ASP.NET Core Web API sample

**[English](README.md) · [Українська](README.ua.md)** · [← Root README](../../README.md)

## What this sample shows

A small controller-based API around the multiton type `DocumentStatus`: it binds from a query string,
serializes as a name, filters and sorts in Gridify, and still supports exhaustive per-member handling in
C#.

- The multiton value travels as a name over HTTP: `"Approved"` in JSON, `status=Approved` in a query.
- Model binding goes through the generated `[TypeConverter]`, with no custom model binder.
- JSON goes through the generated `[JsonConverter]`, with no `JsonSerializerOptions` registration.
- `Match` gives one handler per member, so the compiler checks that every member is handled.
- Gridify filters and orders over the `Status` property directly, by name or by number.
- An in-memory `IQueryable` store replaces a database, so the sample runs without one.

## The multiton type

`DocumentStatus` is a closed set of three ordinary objects, each with a `Value` and a `Name`.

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

The generator emits `DocumentStatusKind`, `Kind`, an exhaustive `Match<TResult>`, and the
`[TypeConverter]` / `[JsonConverter]` attributes.

## How the class is used

**Query-string binding.** The parameter is `DocumentStatus` itself:

```csharp
[HttpGet("by-status")]
public ActionResult<IReadOnlyList<DocumentDto>> GetByStatus([FromQuery] DocumentStatus status) =>
    Ok(store.Query.Where(document => document.Status == status).Select(DocumentDto.From).ToList());
```

The generated `[TypeConverter]` maps `?status=2` through `FromValue` and `?status=Approved` through
`FromName`.

**JSON binding.** `CreateDocumentRequest` declares `DocumentStatus Status`:

```csharp
[HttpPost]
public ActionResult<DocumentDto> Create([FromBody] CreateDocumentRequest request)
```

The body `{"title":"Live","status":"Approved"}` binds by name; a number also works
(`{"title":"Live numeric","status":2}` stored the same member), and responses always write the name.

**Gridify.** After the empty-value guards, the action passes the raw query values to Gridify:

```csharp
query = query.ApplyFiltering(filter);
query = query.ApplyOrdering(orderBy);
```

Gridify resolves `status` through the same `[TypeConverter]`, so a name, a number and `?orderBy=status`
agree.

**Exhaustive `Match`.**

```csharp
return Ok(document.Status.Match(
    _ => DraftActions,
    _ => ApprovedActions,
    _ => RejectedActions));
```

The generated `Match` has one delegate per member and no default arm: a new member fails the build
until handled.

**Enum-like listing of the whole set.**

```csharp
[HttpGet("/statuses")]
public ActionResult<IReadOnlyList<StatusView>> GetStatuses() =>
    Ok(DocumentStatus.All.Select(status => new StatusView(status.Value, status.Name)).ToList());
```

`All` is the closed set in declaration order; `GET /statuses` projects it to value/name pairs.

## Run

```powershell
dotnet run --project samples\MultitonEnums.WebApi.Samples\MultitonEnums.WebApi.Samples.csproj --urls http://127.0.0.1:5187
```

The store starts with one document per status; these responses are real. From another terminal:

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

The seeded documents occupy ids 1–3, so the `POST` returns id 4. Stop the server with Ctrl+C and
verify with `Get-NetTCPConnection -LocalPort 5187 -State Listen`: no output means the port is free.

## Adding it to your own project

```xml
<PackageReference Include="Gridify" />

<ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
<ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

Add `Gridify` only if you use filters or ordering as this sample does. The first reference is the
library; the generator must be an analyzer with `ReferenceOutputAssembly="false"` and not loaded at
runtime. No converter registration in `JsonSerializerOptions` and no custom model binder are needed.

## Hosting it in tests

```csharp
builder.Services.AddControllers().AddApplicationPart(typeof(ApiHost).Assembly);
```

`ApiHost.Build` returns the app without running it, so tests can start it on a random port. MVC only
discovers controllers in the entry assembly by default, so a test process needs the sample assembly added.

## Limits

- No persistence: `InMemoryDocuments` keeps state in a list, so everything resets on restart.
- `Value` must stay stable once stored: it is the identity behind `FromValue`, numeric filters and
  database columns.
- A member declared with a derived type must stay off the API surface: the converter returns the base
  type.
