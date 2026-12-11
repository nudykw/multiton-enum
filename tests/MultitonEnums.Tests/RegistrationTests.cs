using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class RegistrationTests
{
    [Fact]
    public void DuplicateValue_WhenTypeInitializes_ThrowsTypeInitializationException()
    {
        var exception = Assert.Throws<TypeInitializationException>(() =>
        {
            _ = DuplicateValueStatus.All;
        });

        var inner = Assert.IsType<InvalidOperationException>(exception.InnerException);
        Assert.Contains("Duplicate", inner.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateName_WhenTypeInitializes_ThrowsTypeInitializationException()
    {
        var exception = Assert.Throws<TypeInitializationException>(() =>
        {
            _ = DuplicateNameStatus.All;
        });

        var inner = Assert.IsType<InvalidOperationException>(exception.InnerException);
        Assert.Contains("Duplicate", inner.Message, StringComparison.Ordinal);
    }
}
