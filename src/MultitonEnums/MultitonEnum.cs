using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MultitonEnums;

/// <summary>
/// Base type for an "enum-like" closed set of values: the members of the deriving type are
/// instances of that type, registered once and reachable by value and by name.
/// </summary>
/// <typeparam name="TSelf">The deriving type (CRTP), e.g. <c>class Status : MultitonEnum&lt;Status&gt;</c>.</typeparam>
/// <remarks>
/// The base holds the two fields every member needs — <see cref="Value"/> and <see cref="Name"/> —
/// and nothing else; everything domain-specific belongs to the deriving type.
/// Derived types are free to be <c>sealed</c> (recommended) or to stay open for further
/// inheritance; the registry rejects a second member with an already used value or name either way.
/// </remarks>
[DebuggerDisplay("{Name} ({Value})")]
public abstract class MultitonEnum<TSelf> : IEquatable<TSelf>, IComparable<TSelf>, IComparable
    where TSelf : MultitonEnum<TSelf>
{
    private static readonly List<TSelf> Registry = [];
    private static readonly Dictionary<int, TSelf> ByValue = [];
    private static readonly Dictionary<string, TSelf> ByName = new(StringComparer.Ordinal);
    private static ReadOnlyCollection<TSelf>? snapshot;

    /// <summary>Initializes a member of the closed set.</summary>
    /// <param name="value">Stable, unique identifier; it is also the persisted/compare value.</param>
    /// <param name="name">Unique name; it is what <see cref="ToString"/> and JSON return.</param>
    protected MultitonEnum(int value, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Value = value;
        Name = name;

        var self = (TSelf)this;

        if (ByValue.TryGetValue(value, out var existingValue))
        {
            throw new InvalidOperationException(
                $"Duplicate {typeof(TSelf).Name} value '{value}': '{existingValue.Name}' and '{name}'.");
        }

        if (ByName.TryGetValue(name, out var existingName))
        {
            throw new InvalidOperationException(
                $"Duplicate {typeof(TSelf).Name} name '{name}': '{existingName.Value}' and '{value}'.");
        }

        ByValue.Add(value, self);
        ByName.Add(name, self);
        Registry.Add(self);
        Volatile.Write(ref snapshot, null);
    }

    /// <summary>Gets the stable identifier of the member.</summary>
    public int Value { get; }

    /// <summary>Gets the unique name of the member.</summary>
    public string Name { get; }

    /// <summary>Gets all members, in declaration order.</summary>
    /// <remarks>
    /// Safe to call before any member has been touched: the deriving type's static constructor is
    /// executed on demand, so the registry is complete even when <c>All</c> is the first access.
    /// </remarks>
    public static IReadOnlyList<TSelf> All
    {
        get
        {
            EnsureInitialized();
            return Volatile.Read(ref snapshot) ?? CreateSnapshot();
        }
    }

    /// <summary>Returns the member with the given <paramref name="value"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No member has that value.</exception>
    public static TSelf FromValue(int value)
    {
        EnsureInitialized();

        return ByValue.TryGetValue(value, out var member)
            ? member
            : throw new ArgumentOutOfRangeException(nameof(value), value, $"Unknown {typeof(TSelf).Name} value.");
    }

    /// <summary>Returns the member with the given <paramref name="name"/> (ordinal, case-sensitive).</summary>
    /// <exception cref="ArgumentOutOfRangeException">No member has that name.</exception>
    public static TSelf FromName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        EnsureInitialized();

        return ByName.TryGetValue(name, out var member)
            ? member
            : throw new ArgumentOutOfRangeException(nameof(name), name, $"Unknown {typeof(TSelf).Name} name.");
    }

    /// <summary>Tries to return the member with the given <paramref name="value"/>.</summary>
    public static bool TryFromValue(int value, [NotNullWhen(true)] out TSelf? member)
    {
        EnsureInitialized();
        return ByValue.TryGetValue(value, out member);
    }

    /// <summary>Tries to return the member with the given <paramref name="name"/>.</summary>
    public static bool TryFromName(string? name, [NotNullWhen(true)] out TSelf? member)
    {
        EnsureInitialized();
        member = name is not null && ByName.TryGetValue(name, out var found) ? found : null;
        return member is not null;
    }

    /// <summary>Compares members by <see cref="Value"/>.</summary>
    public bool Equals(TSelf? other) => ReferenceEquals(this, other) || (other is not null && Value == other.Value);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is TSelf other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => Value;

    /// <inheritdoc />
    public override string ToString() => Name;

    /// <summary>Orders members by <see cref="Value"/>.</summary>
    public int CompareTo(TSelf? other) => other is null ? 1 : Value.CompareTo(other.Value);

    /// <summary>Returns zero when both members are the same instance, otherwise compares <see cref="Value"/>.</summary>
    public static int Compare(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        return right is null ? 1 : left.Value.CompareTo(right.Value);
    }

    /// <inheritdoc />
    int IComparable.CompareTo(object? obj) => obj switch
    {
        null => 1,
        TSelf other => CompareTo(other),
        _ => throw new ArgumentException($"Object must be of type {typeof(TSelf).Name}.", nameof(obj))
    };

    /// <summary>Compares two members by <see cref="Value"/>; different multiton types cannot be compared.</summary>
    public static bool operator ==(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => Equals(left, right);

    /// <summary>Compares two members by <see cref="Value"/>; different multiton types cannot be compared.</summary>
    public static bool operator !=(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => !Equals(left, right);

    /// <summary>Returns <see langword="true"/> when <paramref name="left"/> sorts before <paramref name="right"/>.</summary>
    public static bool operator <(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => Compare(left, right) < 0;

    /// <summary>Returns <see langword="true"/> when <paramref name="left"/> sorts after <paramref name="right"/>.</summary>
    public static bool operator >(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => Compare(left, right) > 0;

    /// <summary>Returns <see langword="true"/> when <paramref name="left"/> sorts before or equal to <paramref name="right"/>.</summary>
    public static bool operator <=(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => Compare(left, right) <= 0;

    /// <summary>Returns <see langword="true"/> when <paramref name="left"/> sorts after or equal to <paramref name="right"/>.</summary>
    public static bool operator >=(MultitonEnum<TSelf>? left, MultitonEnum<TSelf>? right) => Compare(left, right) >= 0;

    private static ReadOnlyCollection<TSelf> CreateSnapshot()
    {
        var created = Array.AsReadOnly(Registry.ToArray());
        Volatile.Write(ref snapshot, created);
        return created;
    }

    private static void EnsureInitialized() => RuntimeHelpers.RunClassConstructor(typeof(TSelf).TypeHandle);
}
