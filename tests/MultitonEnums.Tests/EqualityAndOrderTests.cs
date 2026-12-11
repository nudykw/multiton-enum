using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class EqualityAndOrderTests
{
    [Fact]
    public void OperatorEquals_WithSameValue_ReturnsTrue() =>
        Assert.True(DocumentStatus.FromValue(2) == DocumentStatus.Approved);

    [Fact]
    public void OperatorNotEquals_WithDifferentValues_ReturnsTrue() =>
        Assert.True(DocumentStatus.Draft != DocumentStatus.Rejected);

    [Fact]
    public void GetHashCode_IsStableForSameValue() =>
        Assert.Equal(DocumentStatus.Approved.GetHashCode(), DocumentStatus.FromValue(2).GetHashCode());

    [Fact]
    public void ToString_ReturnsName() =>
        Assert.Equal("Approved", DocumentStatus.Approved.ToString(), StringComparer.Ordinal);

    [Fact]
    public void CompareTo_OrdersByValue()
    {
        Assert.True(DocumentStatus.Draft.CompareTo(DocumentStatus.Approved) < 0);
        Assert.True(DocumentStatus.Rejected.CompareTo(DocumentStatus.Approved) > 0);
        Assert.Equal(0, DocumentStatus.Approved.CompareTo(DocumentStatus.FromValue(2)));
    }

    [Fact]
    public void ComparisonOperators_OrderByValue()
    {
        Assert.True(DocumentStatus.Draft < DocumentStatus.Approved);
        Assert.True(DocumentStatus.Rejected > DocumentStatus.Approved);
        Assert.True(DocumentStatus.Approved <= DocumentStatus.FromValue(2));
        Assert.True(DocumentStatus.Approved >= DocumentStatus.FromValue(2));
    }

    [Fact]
    public void CompareTo_WithNull_ReturnsPositive() => Assert.True(DocumentStatus.Draft.CompareTo(null) > 0);

    [Fact]
    public void NonGenericCompareTo_WithForeignMultitonType_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() => ((IComparable)DocumentStatus.Draft).CompareTo(Priority.Low));
}
