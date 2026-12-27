namespace Gareth.Api.Admin;

public static class UpgradeItemNames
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
    ];

    private static readonly Dictionary<long, UpgradeItemName> Names = InDisplayOrder
        .SelectMany(category => category.Items.Select(item => (item.MasterItemId, item.Name, Category: category.Name)))
        .Select((item, position) => (item.MasterItemId, Name: new UpgradeItemName(item.Name, item.Category, position)))
        .ToDictionary(item => item.MasterItemId, item => item.Name);

    public static UpgradeItemName Of(long masterItemId) =>
        Names.TryGetValue(masterItemId, out var name) ? name : new UpgradeItemName($"Item {masterItemId}", OtherItems, int.MaxValue);

    private sealed record Category(string Name, IReadOnlyList<Item> Items);

    private sealed record Item(long MasterItemId, string Name);
}
