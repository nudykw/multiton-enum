# MultitonEnums — бібліотека

**[English](README.md) · [Українська](README.ua.md)** · [← Головний README](../README.ua.md)

`MultitonEnum<TSelf>` перетворює **закриту множину значень** на ієрархію класів: кожен член — це
singleton-екземпляр похідного типу, зареєстрований один раз, доступний за значенням і за іменем, із
правом нести будь-які додаткові поля. Ви користуєтесь ним як `enum` (`Status.Approved`, `==`,
сортування, `ToString()`, парсинг), але можете його розширювати (`DisplayName`, `IsTerminal`,
`EscalationMinutes`, похідні члени).

```csharp
public sealed partial class DocumentStatus : MultitonEnum<DocumentStatus>
{
    public static readonly DocumentStatus Draft = new(1, nameof(Draft)) { DisplayName = "Чернетка" };
    public static readonly DocumentStatus Approved = new(2, nameof(Approved)) { DisplayName = "Затверджено", IsTerminal = true };

    private DocumentStatus(int value, string name) : base(value, name) => DisplayName = name;

    public string DisplayName { get; private init; }
    public bool IsTerminal { get; private init; }
}
```

## Що дає базовий тип

| Член | Поведінка |
|---|---|
| `Value` (`int`) | стабільний ідентифікатор; він же значення для порівняння та збереження |
| `Name` (`string`) | унікальне ім'я; його повертають `ToString()` і JSON |
| `All` | усі члени в порядку оголошення; той самий масив на кожен виклик |
| `FromValue` / `TryFromValue` | пошук за `Value`; версія, що кидає, — `ArgumentOutOfRangeException` |
| `FromName` / `TryFromName` | пошук за `Name`, ordinal і чутливий до регістру |
| `Equals` / `GetHashCode` | рівність за `Value`; `GetHashCode() == Value` |
| `CompareTo`, `==`, `!=`, `<`, `<=`, `>`, `>=` | порядок за `Value`, без боксингу |
| `ToString()` | `Name` |

Реєстрація другого члена з уже використаним `Value` або `Name` кидає `InvalidOperationException` з
конструктора, тож дублікат падає на статичній ініціалізації типу, а не породжує тихо дві «константи» з
однаковим значенням. `All`/`From*` виконують статичний конструктор похідного типу на вимогу
(`RuntimeHelpers.RunClassConstructor`), тому реєстр повний навіть коли `All` — перше, до чого ви
торкнулись.

## Що в цій теці

| Файл | Призначення |
|---|---|
| `MultitonEnum.cs` | абстрактна CRTP-база: `Value`, `Name`, реєстр, пошук, рівність, порядок |
| `Serialization/MultitonEnumJsonConverter.cs` | `MultitonEnumJsonConverter<TSelf>` і `MultitonEnumJsonConverterFactory` для `System.Text.Json` |
| `ComponentModel/MultitonEnumTypeConverter.cs` | `MultitonEnumTypeConverter<TSelf>` для споживачів `System.ComponentModel` (model binding, Gridify) |

Атрибути `[JsonConverter]` і `[TypeConverter]` на ваш тип додає окремий Roslyn-генератор — див.
[`../generators/MultitonEnum.Generators/README.ua.md`](../generators/MultitonEnum.Generators/README.ua.md).
Обидва класи конвертерів публічні, тому працюють і без генератора — за явної реєстрації.

## Підтримувані фреймворки

Перевірено реальними білдами й запусками на цій машині:

| Ціль | Стан | Примітки |
|---|---|---|
| `net10.0` (TFM бібліотеки) | ✅ | TFM усіх проєктів цього репозиторію; runtime 10.0.16 |
| споживач `net11.0` | ✅ | посилається на `net10.0`-збірку без змін; runtime 11.0.1 |
| .NET 8 / .NET 9 | ⚠️ потрібен переціл | бібліотека таргетує `net10.0`, тому нижчий TFM вимагає змінити `TargetFramework` і перезібрати — API новішого за .NET 10 у коді немає, але цю конфігурацію тут не збирали |
| .NET Framework / `netstandard2.0` | ❌ не збиралось | офлайн-кеш пакетів не має `NETStandard.Library`; з мережею це одна зміна TFM, потрібна для роботи генератора у Visual Studio |
| ASP.NET Core (контролери, minimal APIs, model binding) | ✅ | `samples/MultitonEnums.WebApi.Samples`, `samples/MultitonEnums.Blazor.Samples` |
| Entity Framework Core 10 | ✅ | `samples/MultitonEnums.EfGridify.Samples`; один рядок `HasConversion` на властивість |
| Gridify 2.20.0 | ✅ | згенерований `[TypeConverter]` дає змогу default-маперу знайти властивість |
| Blazor (статичний SSR) | ✅ | `samples/MultitonEnums.Blazor.Samples` |

Бібліотека **не має залежностей поза BCL** (жодного NuGet-пакета), тому не обтяжує ваш граф
залежностей. Вона постачається як пакет `MultitonEnums` (`0.1.0`, `lib/net10.0`); генератор — окремий
пакет `MultitonEnums.Generators` (`analyzers/dotnet/cs`). Обидва пакує CI, а публікує
`.github/workflows/release.yml` за тегом `v*`; до першої публікації в NuGet.org встановлюйте їх із
локальної теки або використовуйте project reference — обидва шляхи нижче.

## Як додати в проєкт

**Варіант A — пакети.** Зберіть пакети, потім додайте обидва з локальної теки:

```powershell
dotnet pack src\MultitonEnums\MultitonEnums.csproj --configuration Release --output artifacts
dotnet pack generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj --configuration Release --output artifacts
dotnet add package MultitonEnums --source artifacts
dotnet add package MultitonEnums.Generators --source artifacts
```

`MultitonEnums.Generators` кладе свою збірку в `analyzers/dotnet/cs`, тож достатньо звичайного
`PackageReference` — без `OutputItemType` і без референсу в рантаймі. Коли пакет буде на NuGet.org,
приберіть аргумент `--source`.

**Варіант B — project references.**

**1. Додайте посилання на бібліотеку.**

```xml
<ItemGroup>
    <ProjectReference Include="..\..\src\MultitonEnums\MultitonEnums.csproj" />
</ItemGroup>
```

**2. Додайте генератор як аналізатор** (рекомендовано, інакше `Kind` і `Match` пишете самі):

```xml
<ItemGroup>
    <ProjectReference Include="..\..\generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj"
                      OutputItemType="Analyzer"
                      ReferenceOutputAssembly="false" />
</ItemGroup>
```

**3. Оголосіть тип:** `partial` (генератор додає члени), `sealed` (рекомендовано: закриває множину),
по одному `public static readonly` полю на члена з **константним** значенням `int`, і приватний
конструктор.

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

Це весь контракт: далі генератор дає `DocumentStatusKind`, `Kind`, `Match<TResult>` і два атрибути
конвертерів. JSON, біндинг `?status=Approved` і Gridify не потребують нічого додаткового; EF — один
рядок мапінгу, див. [EF-семпл](../samples/MultitonEnums.EfGridify.Samples/README.ua.md).

**4. Якщо ви пишете вичерпні `switch` за згенерованим `Kind`,** додайте `CS8524` у свій `NoWarn`:
компілятор завжди бачить «безіменні» значення enum, і без цього придушення switch без discard-арма не
компілюється. `CA1008` (нульовий член) може потребувати того ж. Усередині згенерованого файлу обидва
вже придушені через `#pragma`, тож **заради самого генератора** робити нічого не потрібно.

**Не** реєструйте членів під час роботи: множина закрита за задумом, а зростання ламало б вичерпність
`switch` і порядок `All`. Словник, що змінюється в рантаймі, — це таблиця, а не `enum`.

## Збірка

Бібліотека збирається з налаштуваннями кореня репозиторію (`Directory.Build.props`): `net10.0`,
увімкнений nullable, `AnalysisMode=All`, warnings-as-errors, генерується XML-документація. Збирайте з
кореня репозиторію:

```powershell
dotnet build src\MultitonEnums\MultitonEnums.csproj
```

Тести базового типу, конвертерів і згенерованих членів — у
[`../tests/MultitonEnums.Tests`](../tests/MultitonEnums.Tests); як їх запускати в цьому середовищі,
див. [головний README](../README.ua.md).
