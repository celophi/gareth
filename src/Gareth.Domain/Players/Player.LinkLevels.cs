using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int LinkExpPerClear = 1;
    public const int WeaponExpPerCharacter = 1;

    private readonly LinkLevelBook _linkLevelBook;
    private readonly WeaponLevelBook _weaponLevelBook;

    public IReadOnlyList<LinkLevel> StoredLinkLevels => _linkLevelBook.Stored;

    public IReadOnlyList<LinkLevel> LinkLevels(IMasterDataProvider masterDataProvider) =>
        _linkLevelBook.All(OwnedIdentityIds(masterDataProvider), masterDataProvider);

    public LinkLevelReceipt ReceiveLinkLevels(long? masterIdentityId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var identityIds = masterIdentityId is { } identityId
            ? [identityId]
            : LinkLevels(masterDataProvider).Select(level => level.MasterIdentityId);
        var claim = _linkLevelBook.Receive(identityIds, masterDataProvider);
        var granted = Grant(
            [.. claim.MasterRewardGroupIds.SelectMany(masterDataProvider.QuestRewardsOf).Select(reward => reward.Reward)],
            0,
            masterDataProvider,
            now);

        return new LinkLevelReceipt(
            masterIdentityId is { } single ? [LinkLevelOf(single, masterDataProvider)] : claim.LinkLevels,
            granted);
    }

    public IReadOnlyList<LinkLevel> ConfirmLinkLevels(IEnumerable<long> masterIdentityIds) => _linkLevelBook.Confirm(masterIdentityIds);

    private LinkLevel LinkLevelOf(long masterIdentityId, IMasterDataProvider masterDataProvider) =>
        _linkLevelBook.All([masterIdentityId], masterDataProvider).Single(level => level.MasterIdentityId == masterIdentityId);

    private IEnumerable<long> OwnedIdentityIds(IMasterDataProvider masterDataProvider) =>
        AllCharacters().Select(character => IdentityOf(character.MasterCharacterId, masterDataProvider)).Where(identityId => identityId > 0);

    private static long IdentityOf(long masterCharacterId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.GetCharacter(masterCharacterId) is { MasterIdentityId: > 0 } character ? character.MasterIdentityId : 0;

    private BondGrowth GrowBonds(IReadOnlyList<QuestPartyMember> members, bool isCleared, IMasterDataProvider masterDataProvider)
    {
        if (!isCleared)
        {
            return BondGrowth.None;
        }

        var own = members.Where(member => !member.IsSupport && member.CharacterId.Length > 0).ToList();
        var levelsBefore = _linkLevelBook.Stored.ToDictionary(level => level.MasterIdentityId, level => level.Level);
        var linkLevels = _linkLevelBook.Gain(
            own.Select(member => IdentityOf(member.MasterCharacterId, masterDataProvider)).Where(identityId => identityId > 0),
            LinkExpPerClear,
            masterDataProvider);
        var weaponTypes = own.Select(member => masterDataProvider.WeaponTypeOf(CharacterOf(member.CharacterId).MasterWeaponId)).ToList();
        var weaponLevels = _weaponLevelBook.Gain(weaponTypes, WeaponExpPerCharacter, masterDataProvider);

        return new BondGrowth(
            linkLevels,
            [.. linkLevels.Where(level => level.Level > levelsBefore.GetValueOrDefault(level.MasterIdentityId, 1)).Select(level => level.MasterIdentityId)],
            weaponLevels,
            weaponLevels.Count == 0 ? 0 : weaponTypes.Count * WeaponExpPerCharacter);
    }
}
