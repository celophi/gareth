namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    CharacterStatusMasterInfo? FindCharacterStatus(long masterCharacterStatusId);

    CombatStats? FindCharacterAwakingStatus(long masterCharacterAwakingStatusId);

    MemoryGemStatusMasterInfo? FindMemoryGemStatus(long masterMemoryGemStatusId);

    CombatStats? FindMemoryGemRarityStatus(int rarity, int level);

    EquipmentMainOptionEffectMasterInfo? FindEquipmentMainOptionEffect(int groupId, int rarity);

    int FindEquipmentMainOptionStatus(int groupId, int level);
}
