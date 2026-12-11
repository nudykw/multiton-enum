using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class AllTests
{
    [Fact]
    public void All_ReturnsMembersInDeclarationOrder()
    {
        Assert.Collection(
            DocumentStatus.All,
            member => Assert.Same(DocumentStatus.Draft, member),
            member => Assert.Same(DocumentStatus.Approved, member),
            member => Assert.Same(DocumentStatus.Rejected, member));
    }

    [Fact]
    public void All_WhenAccessedBeforeMembersAreTouched_ReturnsCompleteSet()
    {
        Assert.Collection(
            UntouchedColor.All,
            member => Assert.Same(UntouchedColor.Red, member),
            member => Assert.Same(UntouchedColor.Green, member));
    }

    [Fact]
    public void All_ReturnsSameSnapshotOnEveryCall() => Assert.Same(DocumentStatus.All, DocumentStatus.All);
}
