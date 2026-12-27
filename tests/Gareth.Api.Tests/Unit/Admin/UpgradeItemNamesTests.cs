using Gareth.Api.Admin;

namespace Gareth.Api.Tests.Unit.Admin;

public class UpgradeItemNamesTests
{
    [Theory(DisplayName = "Upgrade item names should give the game's name and a category for ")]
    [InlineData("an experience tome", 1020001, "Experience Tome (S)", "Experience Tomes")]
    [InlineData("an echo material", 1030002, "Echo Sprout", "Echo materials")]
    [InlineData("a small alloy", 1050001, "Small Altena Alloy", "Altena Alloys")]
    [InlineData("a medium alloy", 1050002, "Medium Altena Alloy", "Altena Alloys")]
    [InlineData("a large alloy", 1050003, "Large Altena Alloy", "Altena Alloys")]
    [InlineData("an elemental crystal", 1044001, "Salamando Copper", "Elemental crystals")]
    [InlineData("an Awakening Orb", 1070001, "Awakening Orb", "Awakening Orbs")]
    [InlineData("a serum", 1120001, "Health Serum", "Serums")]
    [InlineData("an item it does not know", 1990001, "Item 1990001", "Other items")]
    public void Test1(string _, long masterItemId, string expectedName, string expectedCategory)
    {
        When("I name the item");
        var named = (Name: UpgradeItemNames.Of(masterItemId), Category: UpgradeItemNames.CategoryOf(masterItemId));

        Then("I expect the name and the category");
        named.Should().Be((expectedName, expectedCategory));
    }
}
