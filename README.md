# MultitonEnum

**[English](README.md) · [Українська](README.ua.md)**

[![CI](https://github.com/nudykw/multiton-enum/actions/workflows/ci.yml/badge.svg)](https://github.com/nudykw/multiton-enum/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A closed set of values — like an `enum` — where every member is an object that can carry data,
behaviour and its own type.

## Why `enum` is not enough

- **A member carries nothing but a name and a number.** Extra data has to live in a `switch`, a
  dictionary or a parallel class, and the two drift apart as soon as somebody adds a member.
- **Members cannot have behaviour.** There is no place to put a per-member rule, a localized label or a
  transition function; every call site re-implements it.
- **The set cannot be widened by a type.** A member with its own fields means editing the enum and
  recompiling everything that consumes it.
- **"Closed" is not enforced.** `(Status)42` is a valid value, `Enum.Parse` accepts any number, and an
  undeclared value travels through the application until something fails far from the cause.
- **Exhaustiveness is a warning.** A `switch` over an enum may omit a member; a discard arm hides it, and
  nothing fails until that value appears in production.
- **The wire format depends on configuration.** By default an enum serialises as a number; the textual
  form requires a converter or serializer options, so the contract changes with the setup.

## What this library does about it

| `enum` problem | MultitonEnum |
|---|---|
| data lives apart from the member | fields live on the member; one source of truth |
| no per-member behaviour | methods, extension blocks and derived member types |
| a new member requires editing a shared type | add a field to your class; nothing else changes |
| `(Status)42` is valid | the set is the registry — a value that was never declared cannot be produced |
| a missed `switch` case is a warning | the generated `Kind` enum makes it `CS8509`, a build error; `Match` makes it `CS7036` at every call site |
| JSON/binding needs a converter | the generators ship `[JsonConverter]` and `[TypeConverter]`; the member travels as its name |

```csharp
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { Label = "Draft" };
    public static readonly DocumentStatus Approved = new(2, nameof(Approved)) { Label = "Approved", IsTerminal = true };

    private DocumentStatus(int value, string name) : base(value, name) => Label = name;

    public string Label { get; private init; }
    public bool IsTerminal { get; private init; }
}
```

```csharp
DocumentStatus.Approved.Label        // "Approved" — data lives on the member
DocumentStatus.FromName("Approved")  // lookup; throws for an unknown name
status.Kind switch { … }             // exhaustive: a new member breaks the build (CS8509)
status.Match(onDraft, onApproved)    // one handler per member; a new member breaks every call (CS7036)
JsonSerializer.Serialize(status)     // "Approved", no options, no registration
```

`Kind`, `Match` and the two converter attributes are **generated** — the type only declares its members.

## Install

```powershell
dotnet add package MultitonEnums
dotnet add package MultitonEnums.Generators
```

Not on NuGet.org yet: the packages are built locally, see [docs/library.md](docs/library.md#install) for
the folder-feed and project-reference routes.

## Learn more

| | |
|---|---|
| [docs/library.md](docs/library.md) | the base type, parity with `enum`, deliberate costs, limits, platforms |
| [docs/switch-case.md](docs/switch-case.md) | exhaustive `switch`: `Kind`, `Match`, and why `case Status.Approved:` is impossible |
| [generators/…/README.md](generators/MultitonEnum.Generators/README.md) | what the source generator emits and how it is wired |
| [samples/MultitonEnums.Samples](samples/MultitonEnums.Samples/README.md) | console tour: members, parsing, ordering, JSON |
| [samples/MultitonEnums.EfGridify.Samples](samples/MultitonEnums.EfGridify.Samples/README.md) | EF Core entity + Gridify, printed SQL |
| [samples/MultitonEnums.WebApi.Samples](samples/MultitonEnums.WebApi.Samples/README.md) | ASP.NET Core controllers, `?status=Approved`, POST JSON |
| [samples/MultitonEnums.Blazor.Samples](samples/MultitonEnums.Blazor.Samples/README.md) | localized board (en/uk): localized value, filter and sort |
| [CONTRIBUTING.md](CONTRIBUTING.md) | build, test, code style, pull requests |
| [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | behaviour in the project spaces |
| [LICENSE](LICENSE) | MIT |

Every document has a Ukrainian twin (`*.ua.md`); each area has its own README with the code that matters.
