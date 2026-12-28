using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, string?> characterReleases = Load(
        "MasterCharacter.json", stream => ReadReleaseLabels(stream, "MasterCharacterId"), options.Directory);
    private readonly Dictionary<long, string?> memoryGemReleases = Load(
        "MasterMemoryGem.json", stream => ReadReleaseLabels(stream, "MasterMemoryGemId"), options.Directory);

    public IReadOnlyList<ObtainableMasterInfo> ObtainableCharacters
    {
        get
        {
            var given = GivenBy(RewardType.Character);

            return [.. characters.Values
                .Where(character => character.CharacterType == CharacterMasterInfo.PlayableType && given.Contains(character.MasterCharacterId))
                .Select(character => new ObtainableMasterInfo(
                    character.MasterCharacterId,
                    CharacterNameOf(character),
                    character.Rarity,
                    ReleaseOf(characterReleases[character.MasterCharacterId])))];
        }
    }

    public IReadOnlyList<ObtainableMasterInfo> ObtainableMemoryGems
    {
        get
        {
            var given = GivenBy(RewardType.MemoryGem);

            return [.. memoryGems.Values
                .Where(memoryGem => !memoryGem.IsMaterial && given.Contains(memoryGem.MasterMemoryGemId))
                .Select(memoryGem => new ObtainableMasterInfo(
                    memoryGem.MasterMemoryGemId,
                    memoryGemNames.GetValueOrDefault(memoryGem.MasterMemoryGemId),
                    memoryGem.Rarity,
                    ReleaseOf(memoryGemReleases[memoryGem.MasterMemoryGemId])))];
        }
    }

    private string? CharacterNameOf(CharacterMasterInfo character) =>
        (identityNames.GetValueOrDefault(character.MasterIdentityId), characterTitles.GetValueOrDefault(character.MasterCharacterId)) switch
        {
            (null, _) => null,
            ({ } name, null) => name,
            ({ } name, { } title) => $"{name} ({title})",
        };

    private HashSet<long> GivenBy(RewardType rewardType) =>
    [
        .. rewards.Values.SelectMany(rows => rows).Where(row => row.LotteryRewardType == (int)rewardType).Select(row => row.LotteryRewardId),
        .. questRewards.Values.SelectMany(rows => rows).Where(row => row.RewardType == rewardType).Select(row => row.RewardItemId),
    ];
}
