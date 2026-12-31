namespace Gareth.Api.Admin;

public static class InventoryItemNames
{
    public const string OtherItems = "Other items";

    private static readonly IReadOnlyList<Category> InDisplayOrder =
    [
        new("Experience Tomes",
        [
            new(1020001, "Experience Tome (S)"),
            new(1020002, "Experience Tome (M)"),
            new(1020003, "Experience Tome (L)"),
        ]),
        new("AP and SP Fillers",
        [
            new(1061001, "AP Filler (S)"),
            new(1061002, "AP Filler (L)"),
            new(1062001, "SP Filler (S)"),
            new(1062002, "SP Filler (L)"),
        ]),
        new("Altena Alloys",
        [
            new(1050001, "Altena Alloy (S)"),
            new(1050002, "Altena Alloy (M)"),
            new(1050003, "Altena Alloy (L)"),
        ]),
        new("Serums",
        [
            new(1120001, "Health Serum"),
            new(1120002, "Magic Serum"),
            new(1120003, "Strength Serum"),
            new(1120004, "Constitution Serum"),
            new(1120005, "Intellect Serum"),
            new(1120006, "Spirit Serum"),
            new(1120007, "Luck Serum"),
        ]),
        new("Awakening Orbs",
        [
            new(1070001, "Awakening Orb"),
        ]),
        new("Echo materials",
        [
            new(1030001, "Echo Seed"),
            new(1030002, "Echo Sprout"),
            new(1030003, "Echo Bloom"),
        ]),
        new("Elemental crystals",
        [
            new(1041001, "Gnome Copper"),
            new(1041002, "Gnome Silver"),
            new(1041003, "Gnome Gold"),
            new(1042001, "Sylphid Copper"),
            new(1042002, "Sylphid Silver"),
            new(1042003, "Sylphid Gold"),
            new(1043001, "Undine Copper"),
            new(1043002, "Undine Silver"),
            new(1043003, "Undine Gold"),
            new(1044001, "Salamando Copper"),
            new(1044002, "Salamando Silver"),
            new(1044003, "Salamando Gold"),
            new(1045001, "Shade Copper"),
            new(1045002, "Shade Silver"),
            new(1045003, "Shade Gold"),
            new(1046001, "Lumina Copper"),
            new(1046002, "Lumina Silver"),
            new(1046003, "Lumina Gold"),
            new(1047001, "Luna Copper"),
            new(1047002, "Luna Silver"),
            new(1047003, "Luna Gold"),
            new(1048001, "Dryad Copper"),
            new(1048002, "Dryad Silver"),
            new(1048003, "Dryad Gold"),
            new(1049000, "Benevodon Prismacoin"),
        ]),
        new("Boost items",
        [
            new(1100004, "Curious Cookie"),
            new(1100001, "Ample Incense"),
        ]),
        new("Harvest tickets",
        [
            new(1080002, "4★ Ally-Echo Harvest Ticket"),
            new(1080003, "Release Celebration 4★ Memogem-Echo Harvest Ticket"),
            new(1080004, "Bronze Harvest Ticket"),
            new(1080005, "4★ Light/Dark Ally-Echo Harvest Ticket"),
            new(1080006, "Mana Series 31st Anniversary 4★ Ally-Echo Harvest Ticket"),
            new(1080007, "3 Million Downloads Celebration 4★ Ally-Echo Harvest Ticket"),
            new(1080008, "Returning Echo Campaign 4★ Ally-Echo Harvest Ticket"),
            new(1080009, "LoM Anniversary 4★ Ally-Echo Harvest Ticket"),
            new(1080010, "3 Million Downloads Celebration Harvest Ticket"),
            new(1080011, "100th Day Anniversary Harvest Ticket"),
            new(1080012, "4★ Fire/Water Ally-Echo Harvest Ticket"),
            new(1080013, "100th Day Anniversary 4★ Ally-Echo Harvest Ticket"),
            new(1080014, "Phantom Slayer Harvest 4★ Ally-Echo Harvest Ticket"),
            new(1080015, "100th Day Anniversary Part 3 4★ Ally-Echo Harvest Ticket"),
            new(1080016, "100th Day Anniversary Part 3 4★ Memogem-Echo Harvest Ticket"),
            new(1080017, "4 Million Downloads Celebration Harvest Ticket"),
            new(1080018, "4★ Wind/Dark Ally-Echo Harvest Ticket"),
            new(1080019, "Half-Year Anniversary Harvest Ticket"),
            new(1080020, "Swashbucklers Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080021, "4 Million Downloads Celebration 4★ Memogem-Echo Harvest Ticket"),
            new(1080022, "Half-Year Anniversary 4★ Ally-Echo Harvest Ticket"),
            new(1080023, "LoM Anime Celebration Harvest Ticket"),
            new(1080024, "Half-Year Anniversary New 4★ Ally-Echo Harvest Ticket"),
            new(1080025, "Starter Support 4★ Ally-Echo Harvest Ticket"),
            new(1080026, "Anime Celebration 4★ Ally-Echo Harvest Ticket"),
            new(1080027, "Anime Celebration 4★ Memogem-Echo Harvest Ticket"),
            new(1080028, "Half-Year Anniversary Part 2 New 4★ Ally-Echo Harvest Ticket"),
            new(1080029, "Half-Year Anniversary Part 3 New 4★ Ally-Echo Harvest Ticket"),
            new(1080030, "Half-Year Anniversary Part 4 New 4★ Ally-Echo Harvest Ticket"),
            new(1080031, "Fallen Immortals Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080032, "Winter Wishes Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080033, "Shyest Santa Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080034, "Jewel Hunter Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080035, "4★ Ally-Echo Harvest Ticket"),
            new(1080036, "4★ Memogem-Echo Harvest Ticket"),
            new(1080037, "New Year Maiden Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080038, "Distant Dawn Dreamer Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080039, "Tomorrow Dawns Anew Harvest New 4★ Ally-Echo Harvest Ticket"),
            new(1080040, "4★ Ally Harvest Ticket"),
        ]),
    ];

    private static readonly Dictionary<long, InventoryItemName> Names = InDisplayOrder
        .SelectMany(category => category.Items.Select(item => (item.MasterItemId, item.Name, Category: category.Name)))
        .Select((item, position) => (item.MasterItemId, Name: new InventoryItemName(item.Name, item.Category, position)))
        .ToDictionary(item => item.MasterItemId, item => item.Name);

    public static InventoryItemName Of(long masterItemId) =>
        Names.TryGetValue(masterItemId, out var name) ? name : new InventoryItemName($"Item {masterItemId}", OtherItems, int.MaxValue);

    private sealed record Category(string Name, IReadOnlyList<Item> Items);

    private sealed record Item(long MasterItemId, string Name);
}
