using Gareth.Domain.Coop;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public CoopRoomHost CoopCard()
    {
        var party = _partyBook.SelectedMultiParty();
        var leaderId = party.Slots.Select(slot => slot.CharacterId).FirstOrDefault(id => id.Length > 0) ?? string.Empty;
        var leader = AllCharacters().FirstOrDefault(character => character.CharacterId == leaderId);

        return new CoopRoomHost(
            Number,
            Profile.Name,
            Rank.Level,
            party.MasterUserTitleId,
            leader?.MasterCharacterId ?? Profile.FavoriteMasterCharacterId,
            leader?.Level ?? 1,
            leader?.Rarity ?? 1);
    }

    public bool HasCleared(long masterQuestChapterId) => QuestChapterAt(masterQuestChapterId).ClearCount > 0;
}
