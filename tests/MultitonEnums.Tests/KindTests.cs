using MultitonEnums.Tests.Fixtures;

namespace MultitonEnums.Tests;

public sealed class KindTests
{
    [Fact]
    public void Kind_CoversEveryDeclaredMemberWithTheSameValueAndName()
    {
        var kinds = Enum.GetValues<DocumentStatusKind>();

        Assert.Equal(DocumentStatus.All.Count, kinds.Length);
        Assert.Collection(
            kinds,
            kind => AssertMirrorsMember(kind, DocumentStatus.Draft),
            kind => AssertMirrorsMember(kind, DocumentStatus.Approved),
            kind => AssertMirrorsMember(kind, DocumentStatus.Rejected));
    }

    [Fact]
    public void Kind_SwitchExpression_HandlesEveryMember() =>
        Assert.Collection(
            DocumentStatus.All,
            member => Assert.Equal("draft", DescribeByKind(member), StringComparer.Ordinal),
            member => Assert.Equal("approved", DescribeByKind(member), StringComparer.Ordinal),
            member => Assert.Equal("rejected", DescribeByKind(member), StringComparer.Ordinal));

    [Fact]
    public void Match_DispatchesToTheHandlerOfTheMember() =>
        Assert.Equal(
            "draft",
            DocumentStatus.Draft.Match(_ => "draft", _ => "approved", _ => "rejected"),
            StringComparer.Ordinal);

    [Fact]
    public void FromValue_WithKindValue_ReturnsMemberWhoseKindIsThatKind() =>
        Assert.All(
            Enum.GetValues<DocumentStatusKind>(),
            kind => Assert.Equal(kind, DocumentStatus.FromValue((int)kind).Kind));

    private static void AssertMirrorsMember(DocumentStatusKind kind, DocumentStatus member)
    {
        Assert.Equal(member.Kind, kind);
        Assert.Equal(member.Value, (int)kind);
        Assert.Equal(member.Name, kind.ToString(), StringComparer.Ordinal);
    }

    // No discard arm: a member added to DocumentStatusKind breaks the build here (CS8509).
    private static string DescribeByKind(DocumentStatus member) => member.Kind switch
    {
        DocumentStatusKind.Draft => "draft",
        DocumentStatusKind.Approved => "approved",
        DocumentStatusKind.Rejected => "rejected"
    };
}
