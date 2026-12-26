using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public static class StarterRoster
{
    public const string AvatarCharacterId = "c00000001";
    public const string CompanionCharacterId = "c00000002";
    public const string SecondCompanionCharacterId = "c00000000";

    public const long HoneycombMasterCharacterId = 600211104001;
    public const long HawkeyeMasterCharacterId = 600210305001;

    public const int AvatarRarity = 1;
    public const int HoneycombRarity = 2;
    public const int HawkeyeRarity = 3;
    public const int SecondCompanionRarity = 2;

    public const int StarterLevel = 1;

    public static CharacterRecord Avatar(Gender gender, DateTimeOffset registeredAt)
    {
        var (masterCharacterId, masterWeaponId) = AvatarMasterCharacter(gender);

        return new CharacterRecord(
            AvatarCharacterId, masterCharacterId, AvatarRarity, StarterLevel, 0, masterWeaponId, registeredAt);
    }

    public static CharacterRecord Companion(long masterCharacterId, DateTimeOffset registeredAt) =>
        masterCharacterId == HoneycombMasterCharacterId
            ? new(CompanionCharacterId, HoneycombMasterCharacterId, HoneycombRarity, StarterLevel, 0, 3201000028, registeredAt)
            : new(CompanionCharacterId, HawkeyeMasterCharacterId, HawkeyeRarity, StarterLevel, 0, 3201000021, registeredAt);

    public static CharacterRecord SecondCompanion(DateTimeOffset registeredAt) =>
        new(SecondCompanionCharacterId, 600211103001, SecondCompanionRarity, StarterLevel, 0, 3201000002, registeredAt);

    private static (long MasterCharacterId, long MasterWeaponId) AvatarMasterCharacter(Gender gender) => gender switch
    {
        Gender.Female => (600211102001, 3201000050),
        _ => (600211101001, 3201000032),
    };
}
