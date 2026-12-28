using Gareth.Api.Admin;

namespace Gareth.Api.Tests.Unit.Admin;

public class InventoryItemNamesTests
{
    [Theory(DisplayName = "Inventory item names should give the game's name and a category for ")]
    [InlineData("an experience tome", 1020001, "Experience Tome (S)", "Experience Tomes")]
    [InlineData("an echo material", 1030002, "Echo Sprout", "Echo materials")]
    [InlineData("an alloy", 1050003, "Altena Alloy (L)", "Altena Alloys")]
    [InlineData("the crystal for every element", 1049000, "Benevodon Prismacoin", "Elemental crystals")]
    [InlineData("an elemental crystal", 1044001, "Salamando Copper", "Elemental crystals")]
    [InlineData("an Awakening Orb", 1070001, "Awakening Orb", "Awakening Orbs")]
    [InlineData("a serum", 1120001, "Health Serum", "Serums")]
    [InlineData("a harvest ticket", 1080003, "Release Celebration 4★ Memogem-Echo Harvest Ticket", "Harvest tickets")]
    [InlineData("an item it does not know", 1990001, "Item 1990001", "Other items")]
    public void Test1(string _, long masterItemId, string expectedName, string expectedCategory)
    {
        When("I name the item");
        var named = InventoryItemNames.Of(masterItemId);

        Then("I expect the name and the category");
        (named.Name, named.Category).Should().Be((expectedName, expectedCategory));
    }
}
