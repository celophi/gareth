using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Quests;

public sealed record QuestBoosts(IReadOnlyList<BoostItemMasterInfo> Items)
{
    public static QuestBoosts None => new([]);

    public IEnumerable<Balance> Consumed => Items.Select(item => new Balance(item.MasterBoostItemId, 1));

    public static QuestBoosts Of(QuestPlay play, QuestBattle? battle, Balances owned, IMasterDataProvider masterDataProvider) =>
        play.IsCleared && battle is not null && battle.MasterQuestChapterId == play.MasterQuestChapterId
            ? new QuestBoosts(
            [
                .. battle.BoostItemIds
                    .Distinct()
                    .Where(id => owned.Of(id).Quantity > 0)
                    .Select(masterDataProvider.FindBoostItem)
                    .OfType<BoostItemMasterInfo>(),
            ])
            : None;

    public int Raise(int amount, BoostType boostType) =>
        amount + (int)((long)amount * Items.Where(item => item.BoostType == boostType).Sum(item => item.Ratio) / BoostItemMasterInfo.FullRatio);
}
