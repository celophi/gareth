using Gareth.Domain.Inventories;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public bool HasConfirmedTutorialLottery => LotteryOf(TutorialLotteryId) is { DrawCount: > 0 };

    public LotteryRecord? LotteryOf(long masterLotteryId) => _lotteries.GetValueOrDefault(masterLotteryId);

    public LotteryDrawOutcome DrawLottery(
        LotteryMasterInfo lottery, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider, DateTimeOffset now)
    {
        if (LotteryOf(lottery.MasterLotteryId)?.HasReachedLimit(lottery.LimitDrawCount) == true)
        {
            throw new GameException(
                GameErrorType.LotteryLimitReached,
                $"Lottery {lottery.MasterLotteryId} allows {lottery.LimitDrawCount} draws.");
        }

        var steps = masterDataProvider.LotteryStepsOf(lottery.MasterLotteryId);
        var step = steps.Count == 0 ? 0 : LotterySteps.After(LotteryOf(lottery.MasterLotteryId)?.Step ?? 0, steps);
        var priced = steps.FirstOrDefault(row => row.Step == step) is { } stepRow ? lottery.At(stepRow) : lottery;

        var items = SpendTicket(priced);
        int? gems = priced.IsPaidWithGems ? SpendGems(priced.GemCost, $"Lottery {lottery.MasterLotteryId}") : null;
        var isTutorial = lottery.MasterLotteryId == TutorialLotteryId;
        var results = new List<LotteryDrawItem>();
        var grantedCharacters = new List<CharacterRecord>();
        var gifts = new List<GiftRecord>();

        foreach (var reward in LotteryRoll.Draw(priced, masterDataProvider, randomProvider))
        {
            var isNewGained = false;

            if (reward.IsCharacter)
            {
                var character = masterDataProvider.GetCharacter(reward.LotteryRewardId);
                isNewGained = !HasCharacter(character.MasterCharacterId);

                if (!isTutorial)
                {
                    var (granted, gift) = GrantCharacterOrGift(character, masterDataProvider, now);
                    grantedCharacters.AddRange(granted is null ? [] : [granted]);
                    gifts.AddRange(gift is null ? [] : [gift]);
                }
            }

            results.Add(new LotteryDrawItem(reward.LotteryRewardId, reward.LotteryRewardType, isNewGained));
        }

        var tradePoints = ReceiveTradePoints(masterDataProvider.FindLotteryPointItem(lottery.MasterLotteryShopId), priced.Point);

        return new LotteryDrawOutcome(
            RecordLotteryDraw(lottery.MasterLotteryId, now, step, priced.Point),
            results,
            grantedCharacters,
            !isTutorial,
            [.. items, .. tradePoints],
            gems,
            gifts);
    }

    private IReadOnlyList<Balance> ReceiveTradePoints(LotteryPointItemMasterInfo? pointItem, int points)
    {
        if (pointItem is null || points == 0)
        {
            return [];
        }

        var room = Math.Max(0, pointItem.MaxLimit - Items.Of(pointItem.MasterLotteryPointItemId).Quantity);
        Items.Receive([new Balance(pointItem.MasterLotteryPointItemId, Math.Min(points, room))]);

        return [Items.Of(pointItem.MasterLotteryPointItemId)];
    }

    private IReadOnlyList<Balance> SpendTicket(LotteryMasterInfo lottery)
    {
        if (!lottery.IsPaidWithTicket)
        {
            return [];
        }

        if (!Items.TrySpend([new Balance(lottery.ConsumeItemId, lottery.TicketCost)]))
        {
            throw new GameException(
                GameErrorType.ItemsInsufficient,
                $"Lottery {lottery.MasterLotteryId} costs {lottery.TicketCost} of item {lottery.ConsumeItemId}.");
        }

        return [Items.Of(lottery.ConsumeItemId)];
    }

    internal LotteryRecord ConfirmTutorialLottery(long masterLotteryId, DateTimeOffset at)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        if (record.DrawCount == 0)
        {
            _lotteries[masterLotteryId] = record.DrawnAt(at, Region);
        }

        return _lotteries[masterLotteryId];
    }

    private LotteryRecord RecordLotteryDraw(long masterLotteryId, DateTimeOffset at, int step, int points)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        var rerollable = masterLotteryId == TutorialLotteryId && record.DrawCount == 0;

        _lotteries[masterLotteryId] = rerollable ? record : record.DrawnAt(at, Region).AdvancedTo(step, points);

        return _lotteries[masterLotteryId];
    }
}
