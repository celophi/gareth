using Gareth.Api.Admin;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Api.Tests.Unit.Admin;

public class InventoryItemNamesTests
{
    [Theory(DisplayName = "Inventory item names should give the game's name and a category for ")]
    [InlineData("an experience tome", 1020001, "Experience Tome (S)", "Experience Tomes")]
    [InlineData("a small AP Filler", 1061001, "AP Filler (S)", "AP and SP Fillers")]
    [InlineData("a large AP Filler", 1061002, "AP Filler (L)", "AP and SP Fillers")]
    [InlineData("a small SP Filler", 1062001, "SP Filler (S)", "AP and SP Fillers")]
    [InlineData("a large SP Filler", 1062002, "SP Filler (L)", "AP and SP Fillers")]
    [InlineData("an echo material", 1030002, "Echo Sprout", "Echo materials")]
    [InlineData("an alloy", 1050003, "Altena Alloy (L)", "Altena Alloys")]
    [InlineData("the crystal for every element", 1049000, "Benevodon Prismacoin", "Elemental crystals")]
    [InlineData("an elemental crystal", 1044001, "Salamando Copper", "Elemental crystals")]
    [InlineData("an Awakening Orb", 1070001, "Awakening Orb", "Awakening Orbs")]
    [InlineData("a serum", 1120001, "Health Serum", "Serums")]
    [InlineData("cookies", 1100004, "Curious Cookie", "Boost items")]
    [InlineData("incense", 1100001, "Ample Incense", "Boost items")]
    [InlineData("a harvest ticket", 1080003, "Release Celebration 4★ Memogem-Echo Harvest Ticket", "Harvest tickets")]
    [InlineData("an item it does not know", 1990001, "Item 1990001", "Other items")]
    public void Test1(string _, long masterItemId, string expectedName, string expectedCategory)
    {
        When("I name the item");
        var named = InventoryItemNames.Of(masterItemId);

        Then("I expect the name and the category");
        (named.Name, named.Category).Should().Be((expectedName, expectedCategory));
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Inventory item names should have a name for every inventory item in the game's real tables")]
    public void Test2()
    {
        Given("the inventory items of the game's extracted master data");
        var directory = RepositoryMasterDirectory();
        GameData.Require(Directory.Exists(directory), $"The extracted master data is not at {directory}.");
        var items = new MasterDataProvider(new MasterDataOptions { Directory = directory }, GameCalendar.Today).InventoryItems;

        When("I look for the ones without a name");
        var unnamed = items.Select(item => item.MasterItemId).Where(id => InventoryItemNames.Of(id).Category == InventoryItemNames.OtherItems);

        Then("I expect none");
        items.Should().NotBeEmpty();
        unnamed.Should().BeEmpty("the dashboard would show these as a number; read their names in the game and add them to InventoryItemNames");
    }

    private static string RepositoryMasterDirectory() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));
}
