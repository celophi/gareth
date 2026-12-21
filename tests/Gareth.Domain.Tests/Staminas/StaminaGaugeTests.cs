using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Tests.Staminas;

public class StaminaGaugeTests
{
    private static readonly DateTimeOffset SpentAt = new(2022, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory(DisplayName = "A stamina gauge should come back one point every recovery time ")]
    [InlineData("and keep the part of the next point", 11, 4, 10)]
    [InlineData("and stop at the most, from then on", 200, 20, 200)]
    [InlineData("and not at all before the first point", 4, 2, 0)]
    public void Test1(string _, int minutesLater, int expectedQuantity, int expectedMinutes)
    {
        Given("2 stamina spent at noon, five minutes a point, up to 20");
        var gauge = new StaminaGauge(2, SpentAt);

        When("I look at it later");
        var settled = gauge.SettledAt(SpentAt.AddMinutes(minutesLater), 20, 300, GameRegion.Americas);

        Then("I expect the quantity and the time it counts from");
        settled.Should().Be(new StaminaGauge(expectedQuantity, SpentAt.AddMinutes(expectedMinutes)));
    }

    [Theory(DisplayName = "A stamina gauge should count from now ")]
    [InlineData("when it is at or over the most", 25, 60)]
    [InlineData("when the clock is earlier than its time", 2, -60)]
    public void Test2(string _, int quantity, int minutesLater)
    {
        Given("a gauge with that quantity");
        var gauge = new StaminaGauge(quantity, SpentAt);

        When("I look at it at that time");
        var now = SpentAt.AddMinutes(minutesLater);
        var settled = gauge.SettledAt(now, 20, 300, GameRegion.Americas);

        Then("I expect the quantity kept, counting from then");
        settled.Should().Be(new StaminaGauge(quantity, now));
    }
}
