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
    IReadOnlyList<object> StatusItems,
    bool IsLocked,
    long RegisteredAt)
{
    public static CharacterStructViewModel From(CharacterRecord character) => From(character, []);

    public static CharacterStructViewModel From(CharacterRecord character, IReadOnlyList<string> equipmentIds) => new(
        character.CharacterId,
        character.MasterCharacterId,
        character.Rarity,
        character.Exp,
        character.Level,
        0,
        character.MasterWeaponId,
        0,
        character.ManaBoardPanelIds,
        [],
        string.Empty,
        equipmentIds,
        [],
        false,
        character.RegisteredAt.ToUnixTimeSeconds());
}
