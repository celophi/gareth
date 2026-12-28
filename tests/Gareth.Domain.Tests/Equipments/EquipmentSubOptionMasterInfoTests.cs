using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Equipments;

public class EquipmentSubOptionMasterInfoTests
{
    [Theory(DisplayName = "A bonus stat should be gold in the top tenth of its range, as on original screenshots, for ")]
    [InlineData("CON 4.6%", 2, 10340, 10460, 10460, true)]
    [InlineData("CON 4.5%", 2, 10340, 10460, 10450, true)]
    [InlineData("HP 4.4%", 2, 10340, 10460, 10440, false)]
    [InlineData("STR 2.3%", 2, 10170, 10230, 10230, true)]
    [InlineData("STR 2.1%", 2, 10170, 10230, 10210, false)]
    [InlineData("HP 60", 1, 45, 61, 60, true)]
    [InlineData("HP 55", 1, 45, 61, 55, false)]
    [InlineData("LCK 25", 1, 19, 25, 25, true)]
    [InlineData("LCK 23", 1, 19, 25, 23, false)]
    public void Test1(string _, int valueType, int minValue, int maxValue, int value, bool expected)
    {
        Given("a bonus stat of 5-star gear");
        var subOption = new EquipmentSubOptionMasterInfo(1, 1, valueType, minValue, maxValue);

        When("it has that value");
        var isHigh = subOption.IsHigh(value);

        Then("I expect gold only near the top");
        isHigh.Should().Be(expected);
    }
}
