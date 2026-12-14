using System.Text.Json;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

internal class LotteryService(
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ILotteryService
{
    public async Task<LotteryDrawOutcome> DrawAsync(string? userId, long masterLotteryId)
    {
        var player = await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

        var lottery = masterDataProvider.FindLottery(masterLotteryId)
            ?? throw new GameException(GameErrorType.LotteryNotFound, $"No MasterLottery row has id {masterLotteryId}.");

        if (player.LotteryOf(masterLotteryId)?.HasReachedLimit(lottery.LimitDrawCount) == true)
        {
            throw new GameException(
                GameErrorType.LotteryLimitReached,
                $"Lottery {masterLotteryId} allows {lottery.LimitDrawCount} draws.");
        }

        var isTutorial = masterLotteryId == Player.TutorialLotteryId;
        var rateGroups = masterDataProvider.RateGroupsOf(lottery.MasterLotteryRateGroupId);

        if (rateGroups.Count == 0)
        {
            throw new GameException(GameErrorType.LotteryNotFound, $"Lottery {masterLotteryId} has no rate group rows.");
        }

        var results = new List<LotteryDrawItem>();
        var grantedCharacters = new List<CharacterRecord>();

        for (var draw = 0; draw < lottery.RewardCount; draw++)
        {
            var reward = PickReward(PickWeighted(rateGroups));
            var isNewGained = false;

            if (reward.IsCharacter)
            {
                var character = masterDataProvider.GetCharacter(reward.LotteryRewardId);
                isNewGained = !player.HasCharacter(character.MasterCharacterId);

                if (isNewGained && !isTutorial)
                {
                    grantedCharacters.Add(player.GrantCharacter(
                        character.MasterCharacterId, character.Rarity, character.MasterWeaponId, timeProvider.GetUtcNow()));
                }
            }

            results.Add(new LotteryDrawItem(reward.MasterLotteryRewardId, reward.LotteryRewardType, isNewGained));
        }

        var record = player.RecordLotteryDraw(masterLotteryId, timeProvider.GetUtcNow());

        if (!isTutorial)
        {
            await playerRepository.UpdateAsync(player);
        }

        return new LotteryDrawOutcome(record, results, grantedCharacters);
    }

    private LotteryRateGroup PickWeighted(IReadOnlyList<LotteryRateGroup> rateGroups)
    {
        var totalRate = rateGroups.Sum(group => group.Rate);
        var roll = randomProvider.NextInt(totalRate);

        foreach (var group in rateGroups)
        {
            if (roll < group.Rate)
            {
                return group;
            }

            roll -= group.Rate;
        }

        return rateGroups[^1];
    }

    private LotteryRewardMasterInfo PickReward(LotteryRateGroup rateGroup)
    {
        var rewards = masterDataProvider.RewardsOf(rateGroup.MasterLotteryRewardGroupId);

        if (rewards.Count == 0)
        {
            throw new GameException(
                GameErrorType.LotteryNotFound,
                $"Reward group {rateGroup.MasterLotteryRewardGroupId} has no reward rows.");
        }

        return rewards[randomProvider.NextInt(rewards.Count)];
    }
}
