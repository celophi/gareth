namespace Gareth.Domain.Providers.MasterData;

public sealed record CharacterMasterInfo(
    long MasterCharacterId,
    int Rarity,
    long MasterWeaponId,
    int MasterCharacterLevelGroupId = 1,
    long MasterCharacterStatusWaterLimitId = 0,
    long MasterIdentityId = 0)
{
    public const int PlayableType = 1;

    public const int MainCharacterType = 2;

    public const int EvolveMaterialType = 4;

    public const int LimitBreakMaterialType = 5;

    public const int AnyAttribute = 9;

    public int CharacterType { get; init; } = PlayableType;

    public int Attribute { get; init; }

    public long MasterCharacterStatusId { get; init; }

    public long MasterCharacterAwakingStatusId { get; init; }

    public long LimitbreakTargetCharacterId { get; init; }

    public long LimitbreakMaterialCharacterId { get; init; }

    public long MasterSellItemLotteryGroupId1 { get; init; }

    public long MasterSellItemLotteryGroupId2 { get; init; }

    public bool CanLimitBreakWith(CharacterMasterInfo material) =>
        LimitbreakMaterialCharacterId != 0
            ? material.MasterCharacterId == LimitbreakMaterialCharacterId
            : material.MasterCharacterId == MasterCharacterId
                || (material.CharacterType == LimitBreakMaterialType && material.LimitbreakTargetCharacterId == MasterCharacterId)
                || (material.CharacterType == LimitBreakMaterialType
                    && material.LimitbreakTargetCharacterId == 0
                    && material.Rarity == Rarity
                    && (material.Attribute == Attribute || material.Attribute == AnyAttribute));
}
