# Exhaustive `switch` over the closed set

**[English](switch-case.md) · [Українська](switch-case.ua.md)** · [← README](../README.md)

A `case` for a member is impossible in principle: the language requires a compile-time constant in the
pattern, and a class's static field is not one. The compiler says so directly:

```
error CS9135: A constant value of type 'Status' is expected
```

So "behave like an enum in a `switch`" is solved by the two generated members below; the third option
works without the generator.

## 1. `Kind` — the mirror enum (closest to `enum`)

`DocumentStatusKind` and the `Kind` property are **generated**; the code shows what comes out.

```csharp
public enum DocumentStatusKind { Draft = 1, Approved = 2, Rejected = 3 }

// in DocumentStatus:
public DocumentStatusKind Kind => (DocumentStatusKind)Value;
```

```csharp
var label = status.Kind switch          // no discard arm
{
    DocumentStatusKind.Draft => "draft",
    DocumentStatusKind.Approved => "approved",
    DocumentStatusKind.Rejected => "rejected"
};
```

- named `case` ✔, as in an enum;
- a missing member is a **compile error** `CS8509`; verified message: `The switch expression does not
  handle all possible values … the pattern 'DocumentStatusKind.Rejected' is not covered`;
- two suppressions are needed for this (they are in `Directory.Build.props`): `CS8524` — the compiler
  always sees "unnamed" enum values, so without it an exhaustive `switch` is impossible; and `CA1008` —
  the mirror starts at 1 because it copies `Value`, not 0.

## 2. `Match` — one handler per member (the strongest)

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

A new member ⇒ a new parameter ⇒ **every `Match` call stops compiling** (`CS7036`), with no warning and no
`_` arm. That is stronger than `enum`: there a forgotten `case` is only a warning, easily silenced with a
discard arm.

## 3. Without the generator: `when` guards or `Value`

```csharp
var label = status switch
{
    var s when s == DocumentStatus.Draft => "draft",
    var s when s == DocumentStatus.Approved => "approved",
    _ => throw new UnreachableException($"Unhandled status '{status}'.")
};
```

Named `case` labels are lost, and exhaustiveness is not checked — the discard arm is the only thing that
catches a new member, at runtime.

## Comparison

| Option | Named `case` | Missing member | Cost |
|---|---|---|---|
| `switch (status.Value)` | ❌ numbers | ❌ no check | none |
| `case var s when s == …` | ❌ `when` | ❌ no check | none |
| `Kind` mirror | ✅ | ✅ `CS8509` | synchronization + 2 suppressions |
| `Kind` + generator | ✅ | ✅ `CS8509` | the generator |
| `Match` | ✅ (through lambdas) | ✅ `CS7036` at every call site | a method in the type |
| `enum` + metadata | ✅ | ✅ `CS8509` (after suppressing `CS8524`) | a new value means editing the `enum` |

## Type patterns for derived member types

If a member is declared with its own type (`Priority.Critical : CriticalPriority`), the ordinary type
pattern works — `status switch { CriticalPriority c => …, Priority p => … }` — without exhaustiveness
checking, as with any pattern matching over classes.
