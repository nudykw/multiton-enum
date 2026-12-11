# Вичерпний `switch` по закритій множині

**[English](switch-case.md) · [Українська](switch-case.ua.md)** · [← Головний README](../README.ua.md)

`case` для члена неможливий у принципі: мова вимагає в патерні compile-time константу, а статичне поле
класу нею не є. Компілятор каже прямо:

```
error CS9135: A constant value of type 'Status' is expected
```

Тому «поводитись як enum у `switch`» розв'язують два згенеровані члени нижче; третій варіант працює без
генератора.

## 1. `Kind` — дзеркальний enum (найближче до `enum`)

`DocumentStatusKind` і властивість `Kind` **генеруються**; код показує, що саме виходить.

```csharp
public enum DocumentStatusKind { Draft = 1, Approved = 2, Rejected = 3 }

// у DocumentStatus:
public DocumentStatusKind Kind => (DocumentStatusKind)Value;
```

```csharp
var label = status.Kind switch          // без discard-арма
{
    DocumentStatusKind.Draft => "draft",
    DocumentStatusKind.Approved => "approved",
    DocumentStatusKind.Rejected => "rejected"
};
```

- названі `case` ✔, як в enum;
- пропущений член — **помилка збірки** `CS8509`; перевірене повідомлення: `The switch expression does not
  handle all possible values … the pattern 'DocumentStatusKind.Rejected' is not covered`;
- для цього потрібні два придушення (вони в `Directory.Build.props`): `CS8524` — компілятор завжди бачить
  «безіменні» значення enum, тому без нього вичерпний `switch` неможливий; і `CA1008` — дзеркало
  починається з 1, бо копіює `Value`, а не 0.

## 2. `Match` — по одному обробнику на члена (найсильніше)

```csharp
public TResult Match<TResult>(
    Func<DocumentStatus, TResult> onDraft,
    Func<DocumentStatus, TResult> onApproved,
    Func<DocumentStatus, TResult> onRejected) =>
    Kind switch
    {
        DocumentStatusKind.Draft => onDraft(this),
        DocumentStatusKind.Approved => onApproved(this),
        DocumentStatusKind.Rejected => onRejected(this)
    };
```

Новий член ⇒ новий параметр ⇒ **кожен виклик `Match` перестає компілюватись** (`CS7036`), без
попереджень і без `_`-арма. Це сильніше за `enum`: там забутий `case` — лише warning, який легко загасити
discard-армом.

## 3. Без генератора: `when`-гарди або `Value`

```csharp
var label = status switch
{
    var s when s == DocumentStatus.Draft => "draft",
    var s when s == DocumentStatus.Approved => "approved",
    _ => throw new UnreachableException($"Unhandled status '{status}'.")
};
```

Названі `case` втрачаються, а вичерпність не перевіряється — новий член ловить лише discard-арм, у
рантаймі.

## Порівняння

| Варіант | Названі `case` | Пропущений член | Ціна |
|---|---|---|---|
| `switch (status.Value)` | ❌ числа | ❌ немає перевірки | нульова |
| `case var s when s == …` | ❌ `when` | ❌ немає перевірки | нульова |
| `Kind`-дзеркало | ✅ | ✅ `CS8509` | синхронізація + 2 придушення |
| `Kind` + генератор | ✅ | ✅ `CS8509` | генератор |
| `Match` | ✅ (через лямбди) | ✅ `CS7036` у кожному виклику | метод у типі |
| `enum` + metadata | ✅ | ✅ `CS8509` (після придушення `CS8524`) | нове значення = правка `enum` |

## Type patterns для похідних типів членів

Якщо член оголошений власним типом (`Priority.Critical : CriticalPriority`), працює звичайний type
pattern — `status switch { CriticalPriority c => …, Priority p => … }` — без перевірки вичерпності, як і
будь-який pattern matching над класами.
