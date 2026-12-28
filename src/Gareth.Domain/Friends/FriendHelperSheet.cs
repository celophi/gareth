using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Friends;

public sealed class FriendHelperSheet(
    AccountNumber number,
    PlayerProfile profile,
    UserRank rank,
    GameRegion region,
    DateTimeOffset registeredAt,
    StaminaBars staminaBars,
    PartyBook partyBook,
    Roster roster,
    Armory armory,
    MemoryGemCase memoryGemCase)
{
    public const int AnyAttribute = 0;

    public AccountNumber Number => number;

    public UserId UserId => UserId.For(number);

    public UserStatus StatusAt(DateTimeOffset now, IMasterDataProvider masterDataProvider) => new(
        profile,
        rank,
        staminaBars.StatusOf(false, rank.Level, region, masterDataProvider, now),
        staminaBars.StatusOf(true, rank.Level, region, masterDataProvider, now),
        partyBook.SelectedPartyId,
        partyBook.SelectedMultiPartyId,
        registeredAt);

    public FriendSupporter SupporterFor(int attribute, IMasterDataProvider masterDataProvider)
    {
        var characters = roster.All(profile.Gender, registeredAt);
        var character = ChosenFor(attribute, characters)
            ?? characters.First(character => character.CharacterId == StarterRoster.AvatarCharacterId);
        var view = new CharacterView(character, armory.IdsWornBy(character.CharacterId), memoryGemCase.IdWornBy(character.CharacterId));

        var memoryGem = memoryGemCase.Gems.FirstOrDefault(gem => gem.MemoryGemId == view.MemoryGemId);
        IReadOnlyList<EquipmentRecord> equipments = [.. view.EquipmentIds.Select(armory.PieceOf)];

        return new FriendSupporter(
            attribute,
            view,
            memoryGem,
            equipments,
            CombatPowerCalculator.Calculate(character, equipments, memoryGem, masterDataProvider));
    }

    private CharacterRecord? ChosenFor(int attribute, IReadOnlyList<CharacterRecord> characters) =>
        partyBook.SupportSlotsOrStarter()
            .Where(slot => attribute == AnyAttribute ? slot.CharacterId != StarterRoster.AvatarCharacterId : slot.Attribute == attribute)
            .OrderBy(slot => slot.Attribute)
            .Select(slot => characters.FirstOrDefault(character => character.CharacterId == slot.CharacterId))
            .FirstOrDefault(character => character is not null);
}
