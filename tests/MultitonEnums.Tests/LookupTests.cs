using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class LookupTests
{
    [Fact]
    public void FromValue_WithRegisteredValue_ReturnsSameInstance() =>
        Assert.Same(DocumentStatus.Approved, DocumentStatus.FromValue(2));

    [Fact]
    public void FromName_WithRegisteredName_ReturnsSameInstance() =>
        Assert.Same(DocumentStatus.Rejected, DocumentStatus.FromName("Rejected"));

    [Fact]
    public void FromName_WhenNameDiffersByCase_ThrowsArgumentOutOfRange() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DocumentStatus.FromName("approved"));

    [Fact]
    public void FromValue_WithUnknownValue_ThrowsArgumentOutOfRangeWithParameterName()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => DocumentStatus.FromValue(99));

        Assert.Equal("value", exception.ParamName, StringComparer.Ordinal);
    }

    [Fact]
    public void TryFromValue_WithUnknownValue_ReturnsFalseAndNull()
    {
        Assert.False(DocumentStatus.TryFromValue(99, out var member));
        Assert.Null(member);
    }

    [Fact]
    public void TryFromName_WithNullName_ReturnsFalseAndNull()
    {
        Assert.False(DocumentStatus.TryFromName(null, out var member));
        Assert.Null(member);
    }
}
