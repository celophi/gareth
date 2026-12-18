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

        var isTutorial = lottery.MasterLotteryId == TutorialLotteryId;
        var results = new List<LotteryDrawItem>();
        var grantedCharacters = new List<CharacterRecord>();

        foreach (var reward in LotteryRoll.Draw(lottery, masterDataProvider, randomProvider))
        {
            var isNewGained = false;

            if (reward.IsCharacter)
            {
                var character = masterDataProvider.GetCharacter(reward.LotteryRewardId);
                isNewGained = !HasCharacter(character.MasterCharacterId);

                if (isNewGained && !isTutorial)
                {
                    grantedCharacters.Add(GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now));
                }
            }

            results.Add(new LotteryDrawItem(reward.MasterLotteryRewardId, reward.LotteryRewardType, isNewGained));
        }

        return new LotteryDrawOutcome(RecordLotteryDraw(lottery.MasterLotteryId, now), results, grantedCharacters, !isTutorial);
    }

    internal LotteryRecord ConfirmTutorialLottery(long masterLotteryId, DateTimeOffset at)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        if (record.DrawCount == 0)
        {
            _lotteries[masterLotteryId] = record.DrawnAt(at);
        }

        return _lotteries[masterLotteryId];
    }

    private LotteryRecord RecordLotteryDraw(long masterLotteryId, DateTimeOffset at)
    {
        if (!_lotteries.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        var rerollable = masterLotteryId == TutorialLotteryId && record.DrawCount == 0;

        _lotteries[masterLotteryId] = rerollable ? record : record.DrawnAt(at);

        return _lotteries[masterLotteryId];
    }
}
