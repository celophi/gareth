using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Lotteries;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public bool HasConfirmedTutorialLottery => _lotteryBook.HasConfirmedTutorial;

    public LotteryRecord? LotteryOf(long masterLotteryId) => _lotteryBook.Of(masterLotteryId);

    public LotteryDrawOutcome DrawLottery(
        LotteryMasterInfo lottery, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider, DateTimeOffset now)
    {
        var steps = masterDataProvider.LotteryStepsOf(lottery.MasterLotteryId);
        var step = _lotteryBook.NextStepOf(lottery, steps);
        var priced = steps.FirstOrDefault(row => row.Step == step) is { } stepRow ? lottery.At(stepRow) : lottery;

        var items = SpendTicket(priced);
        int? gems = priced.IsPaidWithGems ? _wallet.SpendGems(priced.GemCost, "A harvest", $"Lottery {lottery.MasterLotteryId}", now) : null;
        var isTutorial = lottery.MasterLotteryId == TutorialLotteryId;
        var results = new List<LotteryDrawItem>();
        var grantedCharacters = new List<CharacterRecord>();
        var gifts = new List<GiftRecord>();
        var memoryGems = new List<MemoryGemRecord>();

        foreach (var reward in LotteryRoll.Draw(priced, masterDataProvider, randomProvider))
        {
            var isNewGained = false;

            if (reward.IsCharacter)
            {
                var character = masterDataProvider.GetCharacter(reward.LotteryRewardId);
                isNewGained = !HasCharacter(character.MasterCharacterId);

                if (!isTutorial)
                {
                    var (kept, held) = KeepCharacters([new Balance(character.MasterCharacterId, 1)], masterDataProvider, now);
                    grantedCharacters.AddRange(kept);
                    gifts.AddRange(held);
                }
            }
            else if (reward.IsMemoryGem)
            {
                isNewGained = MemoryGems.All(gem => gem.MasterMemoryGemId != reward.LotteryRewardId);

                if (!isTutorial)
                {
                    var (kept, held) = KeepMemoryGems([new Balance(reward.LotteryRewardId, 1)], masterDataProvider, now);
                    memoryGems.AddRange(kept);
                    gifts.AddRange(held);
                }
            }

            results.Add(new LotteryDrawItem(reward.LotteryRewardId, reward.LotteryRewardType, isNewGained));
        }

        var tradePoints = ReceiveTradePoints(masterDataProvider.FindLotteryPointItem(lottery.MasterLotteryShopId), priced.Point);

        RecordMissions(new MissionCount(MissionTypes.LotteryCount, isTutorial ? 0 : results.Count));

        return new LotteryDrawOutcome(
            _lotteryBook.RecordDraw(lottery.MasterLotteryId, now, step, priced.Point, Region),
            results,
            grantedCharacters,
            !isTutorial,
            [.. items, .. tradePoints],
            gems,
            gifts)
        {
            MemoryGems = memoryGems,
            OwnedWeapons = OwnedWeaponsOf(masterDataProvider),
            Region = Region,
            DrawnAt = now,
        };
    }

    private IReadOnlyList<Balance> ReceiveTradePoints(LotteryPointItemMasterInfo? pointItem, int points)
    {
        if (pointItem is null || points == 0)
        {
            return [];
        }

        var room = Math.Max(0, pointItem.MaxLimit - Items.Of(pointItem.MasterLotteryPointItemId).Quantity);
        _wallet.ReceiveItems([new Balance(pointItem.MasterLotteryPointItemId, Math.Min(points, room))]);

        return [Items.Of(pointItem.MasterLotteryPointItemId)];
    }

    private IReadOnlyList<Balance> SpendTicket(LotteryMasterInfo lottery)
    {
        if (!lottery.IsPaidWithTicket)
        {
            return [];
        }

        _wallet.SpendItems(
            [new Balance(lottery.ConsumeItemId, lottery.TicketCost)],
            $"Lottery {lottery.MasterLotteryId} costs {lottery.TicketCost} of item {lottery.ConsumeItemId}.");

        return [Items.Of(lottery.ConsumeItemId)];
    }

    internal LotteryRecord ConfirmTutorialLottery(long masterLotteryId, DateTimeOffset at) =>
        _lotteryBook.ConfirmTutorial(masterLotteryId, at, Region);
}
