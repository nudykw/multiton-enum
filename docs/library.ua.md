# Бібліотека

**[English](library.md) · [Українська](library.ua.md)** · [← Головний README](../README.ua.md)

`MultitonEnums` — одна невелика збірка: `MultitonEnum<TSelf>`, JSON-конвертер і `TypeConverter`. Поза BCL
нічого. Генератор постачається окремо (`MultitonEnums.Generators`).

## Встановлення

**Як пакети.** Репозиторій продукує два пакети:

| Пакет | Вміст |
|---|---|
| `MultitonEnums` | `lib/net10.0` — базовий тип і конвертери; без залежностей |
| `MultitonEnums.Generators` | `analyzers/dotnet/cs` — генератор; у рантаймі не завантажується |

```powershell
dotnet add package MultitonEnums
dotnet add package MultitonEnums.Generators
```

У NuGet.org їх ще немає. До публікації — зберіть і встановіть із локальної теки:

```powershell
dotnet pack src\MultitonEnums\MultitonEnums.csproj --configuration Release --output artifacts
dotnet pack generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj --configuration Release --output artifacts
dotnet add package MultitonEnums --source artifacts
dotnet add package MultitonEnums.Generators --source artifacts
```

`MultitonEnums.Generators` кладе збірку в `analyzers/dotnet/cs`, тож достатньо звичайного
`PackageReference` — без `OutputItemType` і без референсу в рантаймі.

**Як project references.**

```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```

`ReferenceOutputAssembly="false"` важливий: без нього збірка генератора копіюється у вихід і
референсується споживачем, що безглуздо й може конфліктувати з власним Roslyn компілятора.

## Оголошення типу

`partial` (генератор додає члени), `sealed` (рекомендовано: закриває множину), по одному
`public static readonly` полю на члена з **константним** `int` і приватний конструктор.

```csharp
using MultitonEnums;

public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft));
    public static readonly DocumentStatus Approved = new(2, nameof(Approved));

    private DocumentStatus(int value, string name) : base(value, name)
    {
    }
}
```

Це весь контракт. Без генератора `Kind` і `Match` пишете самі; JSON і біндинг усе одно працюють, бо обидва
класи конвертерів публічні й можуть бути зареєстровані явно.

## Що дає базовий тип

| Член | Поведінка |
|---|---|
| `Value` (`int`) | стабільний ідентифікатор; він же значення для порівняння та збереження |
| `Name` (`string`) | унікальне ім'я; його повертають `ToString()` і JSON |
| `All` | усі члени в порядку оголошення; той самий read-only список на кожен виклик |
| `FromValue` / `TryFromValue` | пошук за `Value`; версія, що кидає, — `ArgumentOutOfRangeException` |
| `FromName` / `TryFromName` | пошук за `Name`, ordinal, чутливий до регістру |
| `Equals` / `GetHashCode` | рівність за `Value`; `GetHashCode() == Value` |
| `CompareTo`, `==`, `!=`, `<`, `<=`, `>`, `>=` | порядок за `Value`, без боксингу |
| `ToString()` | `Name` |

Реєстр — окремий для кожного закритого типу. Повторне `Value` або `Name` кидає `InvalidOperationException`
з конструктора, тож дублікат падає на статичній ініціалізації типу, а не породжує тихо дві «константи».
`All`/`From*` виконують статичний конструктор похідного типу на вимогу
(`RuntimeHelpers.RunClassConstructor`), тому набір повний навіть коли `All` — перше, до чого торкнулись.

## Паритет з `enum`

| Можливість | Підтримка |
|---|---|
| `DocumentStatus.Approved` | ✅ статичне поле |
| `==`, `!=`, `<`, `<=`, `>`, `>=` | ✅ за `Value`, без боксингу |
| `Equals` / `GetHashCode` | ✅ `GetHashCode == Value` |
| `ToString()` | ✅ `Name` |
| `Enum.GetValues` | ✅ `All` (порядок оголошення, той самий список на кожен виклик) |
| `Enum.Parse` / `TryParse` / `IsDefined` | ✅ `FromName` / `TryFromName` / `FromValue` / `TryFromValue` |
| Сортування, `Distinct`, `OrderBy` | ✅ через `IComparable<TSelf>` |
| JSON як текст | ✅ без реєстрації — згенерований `[JsonConverter]`; `…Factory` — для явного налаштування |
| Model binding / Gridify | ✅ через згенерований `[TypeConverter]` |
| Вичерпний `switch` | ✅ дзеркало `Kind` (`CS8509`) або `Match` — див. [switch-case.ua.md](switch-case.ua.md) |
| Нові поля / методи / похідні члени | ✅ причина існування патерну |
| Реалізація чужих інтерфейсів членом | ❌ (як і в `enum`) |
| `case DocumentStatus.Approved:` | ❌ (патерн вимагає compile-time константи, `CS9135`) |

## Свідомі витрати

Репозиторій збирається з `AnalysisMode=All`, SonarAnalyzer і warnings-as-errors. Три правила вимкнені в
`.editorconfig`, кожне з причиною; `CA1036`/`S1210` не вимкнені, а задоволені реалізацією операторів
порівняння.

| Правило | Чому вимкнено |
|---|---|
| `CA1000` | статичний реєстр і пошук живуть у generic-базі `MultitonEnum<TSelf>` — суть CRTP-патерну |
| `CA1711` | назва навмисно закінчується на `Enum`, за аналогією з `System.Enum` |
| `S4035` | база навмисно не `sealed`: похідні типи розширюють члени, рівність лишається за `Value` |
| `CA1062`, `CA1031`, `CA2007`, `CA1812`, `CS8618` | послаблені, щоб guard-клози, async і внутрішні типи читалися просто |

Додатково в `Directory.Build.props` (`NoWarn`): `CS1591`, `CS8524`, `CA1008`. Останні два — ціна дзеркала
`Kind`, див. [switch-case.ua.md](switch-case.ua.md). Обидва придушені всередині згенерованого файлу через
`#pragma`, тож споживачу не потрібно додавати їх у свій `NoWarn` заради генератора; власний вичерпний
`switch` за `Kind` все ж потребує придушення `CS8524`.

## Межі

- **JSON для похідних членів.** Фабрика конвертерів будує конвертер лише для самого мультитона
  (`Priority`), бо CRTP-обмеження `TSelf : MultitonEnum<TSelf>` не виконується для `CriticalPriority`.
  Оголошуйте такі властивості базовим типом, щоб зберегти текстову форму; член із власним типом
  серіалізується стандартним контрактом.
- **Дублікати падають одразу.** Повторне `Value` або `Name` валить статичну ініціалізацію
  (`TypeInitializationException` → `InvalidOperationException`) — це навмисно.
- **Реєстрації в рантаймі немає.** Плагіни й довідники з БД поза межами: зростання множини ламає
  вичерпність `switch` і порядок `All`. Значення, що змінюється в рантаймі, — це таблиця, а не тип.
- **Похідний тип члена — лише член.** Він не отримує власного `Kind`; він є тільки в базового мультитона.

## Платформи

| Ціль | Стан |
|---|---|
| `net10.0` (TFM бібліотеки) | ✅ TFM усіх проєктів тут; runtime 10.0.16 |
| споживач `net11.0` | ✅ посилається на `net10.0`-збірку без змін; runtime 11.0.1 |
| .NET 8 / .NET 9 | ⚠️ потрібна зміна `TargetFramework`; API новішого за .NET 10 не використовується, але цю конфігурацію тут не збирали |
| .NET Framework / `netstandard2.0` | ❌ не збиралось (офлайн-кеш пакетів); потрібно лише для компілятора Visual Studio |
| ASP.NET Core, EF Core 10, Gridify 2.20.0, Blazor | ✅ див. [семпли](../samples) |
| SDK 10.0.405 і 11.0.101 | ✅ генератор завантажується на обох (скомпільований проти Roslyn 4.5.0) |

`global.json` немає: використовується встановлений SDK.

## Збірка та тести

```powershell
dotnet build MultitonEnums.slnx
dotnet run --project tools\MultitonEnums.TestRunner\MultitonEnums.TestRunner.csproj   # Passed: 81
```

`dotnet test` — канонічна команда там, де VSTest-testhost має потрібний доступ; деякі пісочниці його не
дають, тому існує раннер у процесі — він виконує ті самі `[Fact]`. CI завжди використовує `dotnet test`.
