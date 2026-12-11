# MultitonEnum

**[English](README.md) · [Українська](README.ua.md)**

[![CI](https://github.com/nudykw/multiton-enum/actions/workflows/ci.yml/badge.svg)](https://github.com/nudykw/multiton-enum/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Закрита множина значень — як `enum` — але кожен член є об'єктом, що може нести дані, поведінку й власний
тип.

## Чим `enum` нас не задовольняє

- **Член несе лише ім'я та число.** Додаткові дані доводиться тримати в `switch`, словнику або
  паралельному класі, і вони розходяться щойно хтось додає члена.
- **Член не може мати поведінки.** Немає місця для правила, локалізованої назви чи функції переходу —
  кожне місце виклику реалізує їх заново.
- **Множину не розширити типом.** Член із власними полями означає правку `enum` і перекомпіляцію всього,
  що його споживає.
- **«Закритість» не забезпечена.** `(Status)42` — валідне значення, `Enum.Parse` приймає будь-яке число,
  і незадеклароване значення мандрує застосунком, поки щось не впаде далеко від причини.
- **Вичерпність — лише попередження.** `switch` по enum може пропустити члена; discard-арм це приховує, і
  нічого не падає, поки таке значення не з'явиться в продакшні.
- **Формат на дроті залежить від налаштувань.** Типово enum серіалізується числом; текстова форма
  потребує конвертера або опцій серіалізатора, тож контракт змінюється разом із конфігурацією.

## Що робить ця бібліотека

| Проблема `enum` | MultitonEnum |
|---|---|
| дані живуть окремо від члена | поля живуть на члені; одне джерело істини |
| немає поведінки на члена | методи, блоки розширень і похідні типи членів |
| новий член вимагає правки спільного типу | додайте поле у свій клас; більше нічого не змінюється |
| `(Status)42` валідний | множина — це реєстр; значення, яке ніколи не оголошували, отримати неможливо |
| пропущений `case` — попередження | згенерований `Kind` робить це помилкою `CS8509`; `Match` — `CS7036` у кожному виклику |
| JSON/біндинг потребує конвертера | генератори дають `[JsonConverter]` і `[TypeConverter]`; член їде своїм іменем |

```csharp
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { Label = "Чернетка" };
    public static readonly DocumentStatus Approved = new(2, nameof(Approved)) { Label = "Затверджено", IsTerminal = true };

    private DocumentStatus(int value, string name) : base(value, name) => Label = name;

    public string Label { get; private init; }
    public bool IsTerminal { get; private init; }
}
```

```csharp
DocumentStatus.Approved.Label        // "Затверджено" — дані живуть на члені
DocumentStatus.FromName("Approved")  // пошук; кидає виняток для невідомого імені
status.Kind switch { … }             // вичерпно: новий член ламає збірку (CS8509)
status.Match(onDraft, onApproved)    // один обробник на члена; новий член ламає кожен виклик (CS7036)
JsonSerializer.Serialize(status)     // "Approved", без опцій і реєстрацій
```

`Kind`, `Match` і два атрибути конвертерів **генеруються** — тип оголошує лише свої члени.

## Встановлення

```powershell
dotnet add package MultitonEnums
dotnet add package MultitonEnums.Generators
```

У NuGet.org пакетів ще немає: вони збираються локально — див.
[docs/library.ua.md](docs/library.ua.md#встановлення) про локальну теку та project reference.

## Детальніше

| | |
|---|---|
| [docs/library.ua.md](docs/library.ua.md) | базовий тип, паритет з `enum`, свідомі витрати, межі, платформи |
| [docs/switch-case.ua.md](docs/switch-case.ua.md) | вичерпний `switch`: `Kind`, `Match` і чому `case Status.Approved:` неможливий |
| [generators/…/README.ua.md](generators/MultitonEnum.Generators/README.ua.md) | що генерує генератор і як його підключити |
| [samples/MultitonEnums.Samples](samples/MultitonEnums.Samples/README.ua.md) | консольний огляд: члени, парсинг, порядок, JSON |
| [samples/MultitonEnums.EfGridify.Samples](samples/MultitonEnums.EfGridify.Samples/README.ua.md) | entity EF Core + Gridify, надрукований SQL |
| [samples/MultitonEnums.WebApi.Samples](samples/MultitonEnums.WebApi.Samples/README.ua.md) | контролери ASP.NET Core, `?status=Approved`, POST JSON |
| [samples/MultitonEnums.Blazor.Samples](samples/MultitonEnums.Blazor.Samples/README.ua.md) | локалізована дошка (en/uk): значення, фільтр і сортування |
| [CONTRIBUTING.ua.md](CONTRIBUTING.ua.md) | збірка, тести, стиль, pull request |
| [CODE_OF_CONDUCT.ua.md](CODE_OF_CONDUCT.ua.md) | поведінка в просторах проєкту |
| [LICENSE](LICENSE) | MIT |

Кожен документ має англійського побратима (`*.md`); кожна ділянка має власний README з головним кодом.
