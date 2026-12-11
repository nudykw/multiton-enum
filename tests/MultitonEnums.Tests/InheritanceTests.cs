using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class InheritanceTests
{
    [Fact]
    public void DerivedMember_KeepsFieldsDeclaredByItsOwnType() => Assert.Equal(15, Priority.Critical.EscalationMinutes);

    [Fact]
    public void DerivedMember_IsReachableThroughBaseLookup() => Assert.Same(Priority.Critical, Priority.FromValue(30));

    [Fact]
    public void All_IncludesMembersDeclaredAsDerivedTypes()
    {
        Assert.Collection(
            Priority.All,
            member => Assert.Same(Priority.Low, member),
            member => Assert.Same(Priority.Normal, member),
            member => Assert.Same(Priority.Critical, member));
    }

    [Fact]
    public void Order_SortsDerivedAndBaseMembersTogether()
    {
        var ordered = new[] { Priority.Critical, Priority.Low, Priority.Normal }.Order().ToArray();

        Assert.Collection(
            ordered,
            member => Assert.Same(Priority.Low, member),
            member => Assert.Same(Priority.Normal, member),
            member => Assert.Same(Priority.Critical, member));
    }
}
