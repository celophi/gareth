namespace Gareth.Api.Admin;

public static class UpgradeItemNames
{
    private const string Tomes = "Experience Tomes";
    private const string EchoMaterials = "Echo materials";
    private const string AltenaAlloys = "Altena Alloys";
    private const string AwakeningOrbs = "Awakening Orbs";
    private const string Serums = "Serums";
    private const string ElementalCrystals = "Elemental crystals";

    private static readonly Dictionary<long, (string Name, string Category)> Items = new()
    {
        [1020001] = ("Experience Tome (S)", Tomes),
        [1020002] = ("Experience Tome (M)", Tomes),
        [1020003] = ("Experience Tome (L)", Tomes),
        [1030001] = ("Echo Seed", EchoMaterials),
        [1030002] = ("Echo Sprout", EchoMaterials),
        [1030003] = ("Echo Bloom", EchoMaterials),
        [1050001] = ("Small Altena Alloy", AltenaAlloys),
        [1050002] = ("Medium Altena Alloy", AltenaAlloys),
        [1050003] = ("Large Altena Alloy", AltenaAlloys),
        [1041001] = ("Gnome Copper", ElementalCrystals),
        [1041002] = ("Gnome Silver", ElementalCrystals),
        [1041003] = ("Gnome Gold", ElementalCrystals),
        [1042001] = ("Sylphid Copper", ElementalCrystals),
        [1042002] = ("Sylphid Silver", ElementalCrystals),
        [1042003] = ("Sylphid Gold", ElementalCrystals),
        [1043001] = ("Undine Copper", ElementalCrystals),
        [1043002] = ("Undine Silver", ElementalCrystals),
        [1043003] = ("Undine Gold", ElementalCrystals),
        [1044001] = ("Salamando Copper", ElementalCrystals),
        [1044002] = ("Salamando Silver", ElementalCrystals),
        [1044003] = ("Salamando Gold", ElementalCrystals),
        [1045001] = ("Shade Copper", ElementalCrystals),
        [1045002] = ("Shade Silver", ElementalCrystals),
        [1045003] = ("Shade Gold", ElementalCrystals),
        [1046001] = ("Lumina Copper", ElementalCrystals),
        [1046002] = ("Lumina Silver", ElementalCrystals),
        [1046003] = ("Lumina Gold", ElementalCrystals),
        [1047001] = ("Luna Copper", ElementalCrystals),
        [1047002] = ("Luna Silver", ElementalCrystals),
        [1047003] = ("Luna Gold", ElementalCrystals),
        [1048001] = ("Dryad Copper", ElementalCrystals),
        [1048002] = ("Dryad Silver", ElementalCrystals),
        [1048003] = ("Dryad Gold", ElementalCrystals),
        [1070001] = ("Awakening Orb", AwakeningOrbs),
        [1120001] = ("Health Serum", Serums),
        [1120002] = ("Magic Serum", Serums),
        [1120003] = ("Strength Serum", Serums),
        [1120004] = ("Constitution Serum", Serums),
        [1120005] = ("Intellect Serum", Serums),
        [1120006] = ("Spirit Serum", Serums),
        [1120007] = ("Luck Serum", Serums),
    };

    public static string Of(long masterItemId) =>
        Items.TryGetValue(masterItemId, out var item) ? item.Name : $"Item {masterItemId}";

    public static string CategoryOf(long masterItemId) =>
        Items.TryGetValue(masterItemId, out var item) ? item.Category : "Other items";
}
