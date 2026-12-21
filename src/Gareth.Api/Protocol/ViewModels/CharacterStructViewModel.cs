using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record CharacterStructViewModel(
    string CharacterId,
    long MasterCharacterId,
    int Rarity,
    int Exp,
    int Level,
    int LimitBreakCount,
    long MasterWeaponId,
    long MasterCostumeId,
    IReadOnlyList<long> MasterManaBoardPanelIds,
    IReadOnlyList<long> MasterCharacterStrategyIds,
    string MemoryGemId,
    IReadOnlyList<string> EquipmentIds,
    IReadOnlyList<ItemStructViewModel> StatusItems,
    bool IsLocked,
    long RegisteredAt)
{
    public static CharacterStructViewModel From(CharacterRecord character) => From(character, [], string.Empty);

    public static CharacterStructViewModel From(CharacterRecord character, Player player) =>
        From(character, player.EquipmentIdsOf(character.CharacterId), player.MemoryGemIdOf(character.CharacterId));

    private static CharacterStructViewModel From(CharacterRecord character, IReadOnlyList<string> equipmentIds, string memoryGemId) => new(
        character.CharacterId,
        character.MasterCharacterId,
        character.Rarity,
        character.Exp,
        character.Level,
        character.LimitBreakCount,
        character.MasterWeaponId,
        0,
        character.ManaBoardPanelIds,
        character.StrategyIds,
        memoryGemId,
        equipmentIds,
        [.. character.StatusItems.Select(ItemStructViewModel.From)],
        character.IsLocked,
        character.RegisteredAt.ToUnixTimeSeconds());
}
