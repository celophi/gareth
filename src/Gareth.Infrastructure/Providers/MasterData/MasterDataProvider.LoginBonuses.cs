using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, List<LoginBonusContentMasterInfo>> loginBonusContents = Load("MasterLoginBonusContent.json", ReadLoginBonusContents, options.Directory);
    private readonly Dictionary<long, LoginBonusRow> loginBonuses = Load("MasterLoginBonus.json", ReadLoginBonuses, options.Directory);

    public IReadOnlyList<LoginBonusContentMasterInfo> LoginBonusContentsOf(long masterLoginBonusId) =>
        loginBonusContents.TryGetValue(masterLoginBonusId, out var rows) ? rows : [];

    public IReadOnlyList<LoginBonusMasterInfo> LoginBonuses =>
        [.. loginBonuses.Values.OrderBy(row => row.MasterLoginBonusId).Select(row => new LoginBonusMasterInfo(
            row.MasterLoginBonusId, row.LoginBonusTargetType, row.TargetValue, row.Laps, ReleaseOf(row.ReleaseLabel)))];

    private static Dictionary<long, LoginBonusRow> ReadLoginBonuses(Stream stream) =>
        JsonSerializer.Deserialize<List<LoginBonusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterLoginBonusId);

    private static Dictionary<long, List<LoginBonusContentMasterInfo>> ReadLoginBonusContents(Stream stream) =>
        JsonSerializer.Deserialize<List<LoginBonusContentMasterInfo>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLoginBonusId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Day).ToList());

    private sealed record LoginBonusRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterLoginBonusId { get; init; }

        public int LoginBonusTargetType { get; init; }

        public int TargetValue { get; init; }

        public int Laps { get; init; }
    }
}
