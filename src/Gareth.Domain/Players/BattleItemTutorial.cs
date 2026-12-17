using Gareth.Domain.Inventories;

namespace Gareth.Domain.Players;

internal static class BattleItemTutorial
{
    public const long PrecedingQuestChapterId = 210010001106;

    public const long QuestChapterId = 210010001107;

    public const long CandyItemId = 1010001;

    public static IReadOnlyList<Balance> GiftFor(Player player) =>
        player.QuestChapterAt(PrecedingQuestChapterId).ClearCount > 0
        && player.QuestChapterAt(QuestChapterId).ClearCount == 0
        && player.Items.Of(CandyItemId).Quantity == 0
            ? [new Balance(CandyItemId, 1)]
            : [];
}
