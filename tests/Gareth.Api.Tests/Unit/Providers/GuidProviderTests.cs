using Gareth.Domain.Providers;

namespace Gareth.Api.Tests.Unit.Providers;

public class GuidProviderTests
{
    private readonly GuidProvider _guidProvider = new();

    [Fact(DisplayName = "Guid provider should return a different guid each time")]
    public void Test1()
    {
        When("I create two guids");
        var guids = Enumerable.Range(0, 2).Select(_ => _guidProvider.NewGuid()).ToList();

        Then("I expect them to be different and not empty");
        guids.Should().OnlyHaveUniqueItems().And.NotContain(Guid.Empty);
    }
}
