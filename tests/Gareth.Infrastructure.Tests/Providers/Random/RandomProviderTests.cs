using Gareth.Infrastructure.Providers.Random;

namespace Gareth.Infrastructure.Tests.Providers.Random;

public class RandomProviderTests
{
    private readonly RandomProvider _randomProvider = new();

    [Fact(DisplayName = "Random provider should return numbers from zero up to but not including the maximum")]
    public void Test1()
    {
        When("I draw a thousand numbers below ten");
        var numbers = Enumerable.Range(0, 1000).Select(_ => _randomProvider.NextInt(10)).ToList();

        Then("I expect every number to be from zero to nine, and more than one distinct number");
        numbers.Should().OnlyContain(number => number >= 0 && number < 10);
        numbers.Distinct().Should().HaveCountGreaterThan(1);
    }

    [Fact(DisplayName = "Random provider should return zero when the maximum is one")]
    public void Test2()
    {
        When("I draw a number below one");
        var number = _randomProvider.NextInt(1);

        Then("I expect zero");
        number.Should().Be(0);
    }
}
