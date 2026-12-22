using MythByte.Infrastructure.ContentLoading;

namespace MythByte.IntegrationTests.Content;

public class ContentIdsTests
{
    [Fact]
    public void For_SameKindAndKey_ReturnsSameId()
    {
        Assert.Equal(ContentIds.For("skill", "attack"), ContentIds.For("skill", "attack"));
    }

    [Fact]
    public void For_DifferentKind_ReturnsDifferentId()
    {
        Assert.NotEqual(ContentIds.For("skill", "attack"), ContentIds.For("item", "attack"));
    }

    [Fact]
    public void For_DifferentKey_ReturnsDifferentId()
    {
        Assert.NotEqual(ContentIds.For("skill", "attack"), ContentIds.For("skill", "block"));
    }
}
