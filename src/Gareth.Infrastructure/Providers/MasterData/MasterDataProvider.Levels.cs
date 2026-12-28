using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, List<LinkLevelMasterInfo>> linkLevels = Load(
        "MasterUserLinkLevel.json",
        stream => JsonSerializer.Deserialize<List<LinkLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterIdentityId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(row => new LinkLevelMasterInfo(row.MasterIdentityId, row.Level, row.RequiredExp, row.MasterRewardGroupId))
                    .OrderBy(level => level.Level)
                    .ToList()),
        options.Directory);

    private readonly Dictionary<int, List<WeaponLevelMasterInfo>> weaponLevels = Load(
        "MasterUserWeaponLevel.json",
        stream => JsonSerializer.Deserialize<List<WeaponLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.WeaponType)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(row => new WeaponLevelMasterInfo(row.WeaponType, row.Level, row.RequiredExp))
                    .OrderBy(level => level.Level)
                    .ToList()),
        options.Directory);

    public IReadOnlyList<LinkLevelMasterInfo> LinkLevelsOf(long masterIdentityId) =>
        linkLevels.TryGetValue(masterIdentityId, out var levels) ? levels : [];

    public IReadOnlyList<WeaponLevelMasterInfo> WeaponLevelsOf(int weaponType) =>
        weaponLevels.TryGetValue(weaponType, out var levels) ? levels : [];

    private sealed record LinkLevelRow
    {
        public long MasterIdentityId { get; init; }

        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record WeaponLevelRow
    {
        public int WeaponType { get; init; }

        public int Level { get; init; }

        public int RequiredExp { get; init; }
    }
}
