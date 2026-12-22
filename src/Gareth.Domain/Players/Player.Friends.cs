using Gareth.Domain.Characters;
using Gareth.Domain.Parties;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public PlayerCard Card => new(
        Number,
        Profile.Name,
        Rank,
        Profile.FavoriteMasterCharacterId,
        _partyBook.SelectedTitleId,
        RegisteredAt,
        MissionsSeenAt ?? RegisteredAt);

    public FriendCount CountFriends(int count)
    {
        _friendCount = count;
        RecordMissions();

        return new FriendCount(count);
    }

    public FriendSupporter SupporterFor(int attribute)
    {
        var slot = SupportSlotsOrStarter().FirstOrDefault(slot => slot.Attribute == attribute)
            ?? new SupportPartySlot(attribute, StarterRoster.AvatarCharacterId, 0);
        var characters = AllCharacters();
        var character = characters.FirstOrDefault(character => character.CharacterId == slot.CharacterId)
            ?? characters.First(character => character.CharacterId == StarterRoster.AvatarCharacterId);
        var view = ViewOf(character);

        return new FriendSupporter(
            slot.Attribute,
            view,
            _memoryGemCase.Gems.FirstOrDefault(gem => gem.MemoryGemId == view.MemoryGemId),
            [.. view.EquipmentIds.Select(EquipmentOf)]);
    }
}
