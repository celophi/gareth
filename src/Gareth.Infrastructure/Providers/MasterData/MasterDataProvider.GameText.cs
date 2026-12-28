using System.Text.Json;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, string> characterTitles = Load("L10NCharacter.json", stream => ReadGameText(stream, "title"), options.Directory);
    private readonly Dictionary<long, string> identityNames = Load("L10NIdentity.json", stream => ReadGameText(stream, "name"), options.Directory);
    private readonly Dictionary<long, string> memoryGemNames = Load("L10NMemoryGem.json", stream => ReadGameText(stream, "name"), options.Directory);
    private readonly Dictionary<long, string> harvestNames = Load("L10NLotteryShop.json", stream => ReadGameText(stream, "description"), options.Directory);

    private static Dictionary<long, string> ReadGameText(Stream stream, string key) =>
        JsonSerializer.Deserialize<List<GameTextRow>>(stream, SerializationOptions)!
            .Where(row => row.Key == key && !string.IsNullOrWhiteSpace(row.Text))
            .ToDictionary(row => row.Id, row => row.Text!);

    private sealed record GameTextRow(long Id, string? Key, string? Text);
}
