using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public GrantedRewards CompleteTutorials(
        IEnumerable<long> masterTutorialIds,
        IMasterDataProvider masterDataProvider,
        IEquipmentLotteryService equipmentLotteryService,
        DateTimeOffset now)
    {
        var completed = _tutorialLog.Complete(masterTutorialIds);

        return Grant([.. completed.SelectMany(masterDataProvider.TutorialRewardsOf)], 0, equipmentLotteryService, masterDataProvider, now);
    }

    public IReadOnlyList<Balance> ReceiveTutorialGifts() => _wallet.ReceiveItems(BattleItemTutorial.GiftFor(this));

    public TutorialCharacterChoice ChooseTutorialCharacter(
        long masterCharacterId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (HasConfirmedTutorialLottery)
        {
            var owned = AllCharacters().FirstOrDefault(character => character.HasMasterCharacter(masterCharacterId))
                ?? throw new GameException(
                    GameErrorType.TutorialLotteryInvalid,
                    $"The tutorial lottery is already confirmed; {masterCharacterId} was not granted.");

            return new TutorialCharacterChoice(owned, false) { OwnedWeapons = OwnedWeaponsOf(masterDataProvider) };
        }

        if (!IsInTutorialLotteryPool(masterCharacterId, masterDataProvider))
        {
            throw new GameException(
                GameErrorType.TutorialLotteryInvalid,
                $"{masterCharacterId} is not a character reward of lottery {TutorialLotteryId}.");
        }

        if (!HasCharacter(masterCharacterId))
        {
            var character = masterDataProvider.GetCharacter(masterCharacterId);
            GrantCharacter(character.MasterCharacterId, character.Rarity, character.MasterWeaponId, now);
        }

        ConfirmTutorialLottery(TutorialLotteryId, now);

        return new TutorialCharacterChoice(AllCharacters().First(character => character.HasMasterCharacter(masterCharacterId)), true)
        {
            OwnedWeapons = OwnedWeaponsOf(masterDataProvider),
        };
    }

    private static bool IsInTutorialLotteryPool(long masterCharacterId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.FindLottery(TutorialLotteryId) is { } lottery
        && masterDataProvider.RateGroupsOf(lottery.MasterLotteryRateGroupId)
            .SelectMany(group => masterDataProvider.RewardsOf(group.MasterLotteryRewardGroupId))
            .Any(reward => reward.IsCharacter && reward.LotteryRewardId == masterCharacterId);
}
