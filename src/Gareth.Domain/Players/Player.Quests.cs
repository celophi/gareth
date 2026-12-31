using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int MostDefeatsPaid = QuestLog.MostDefeatsPaid;

    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) => _questLog.ChapterAt(masterQuestChapterId);

    public QuestBattle StartQuest(
        QuestStart start,
        IMasterDataProvider masterDataProvider,
        IRandomProvider randomProvider,
        bool chargesStamina,
        DateTimeOffset now)
    {
        var chapter = masterDataProvider.GetQuestChapter(start.MasterQuestChapterId);
        if (!start.IsRetry)
        {
            EnsureEventOpen(chapter.MasterQuestEpisodeId, masterDataProvider, now);
            _ticketBook.EnsureLeft(masterDataProvider.FindPlayLimit(chapter.MasterQuestEpisodeId), now, Region);
        }

        if (chargesStamina && !start.IsRetry)
        {
            ChargeStamina(chapter, masterDataProvider, now);
        }

        UseHelpers(start.Helpers.Select(helper => helper.Friend), now);

        if (start.IsCoop && !chapter.CanMultiplay)
        {
            throw new GameException(GameErrorType.CoopUnavailable, $"Chapter {chapter.MasterQuestChapterId} can't be played in co-op.");
        }

        return _questLog.BeginBattle(
            start,
            start.IsCoop ? _partyBook.SelectedMultiPartyId : _partyBook.SelectedPartyId,
            !start.IsCoop && IsResumable(chapter, masterDataProvider),
            DropTrialsRatioOf(chapter, masterDataProvider, now),
            masterDataProvider,
            randomProvider);
    }

    private static bool IsResumable(QuestChapterMasterInfo chapter, IMasterDataProvider masterDataProvider) =>
        RankingEventOf(chapter.MasterQuestEpisodeId, masterDataProvider) is null;

    public QuestBattle? ResumableBattle => _questLog.Battle is { CanResume: true } battle ? battle : null;

    private int DropTrialsRatioOf(QuestChapterMasterInfo chapter, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        masterDataProvider.QuestCampaignsOf(chapter.MasterQuestChapterId, chapter.MasterQuestEpisodeId)
            .Where(campaign => campaign.Release.IsOpenAt(now, Region))
            .Select(campaign => campaign.DropTrialsRatio)
            .DefaultIfEmpty(QuestCampaignMasterInfo.FullRatio)
            .Max();

    public QuestContinueOutcome ContinueQuest(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var masterInfo = masterDataProvider.GetQuestChapter(_questLog.Battle?.MasterQuestChapterId ?? 0);
        var battle = _questLog.Continue(masterInfo);
        _wallet.SpendGems(masterInfo.ContinueGemAmount, "A continue in a quest", $"Continuing chapter {masterInfo.MasterQuestChapterId}", now);

        return new QuestContinueOutcome(masterInfo.MaxContinueCount - battle.ContinueCount, Gems);
    }

    public void CancelQuest() => _questLog.AbandonBattle();

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService, DateTimeOffset now)
    {
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var coopRoomId = play.IsCoop ? _questLog.Battle?.CoopRoomId ?? string.Empty : string.Empty;
        var consumed = ItemsConsumedIn(play, _questLog.Battle);
        var settled = _questLog.Settle(play, masterInfo, masterDataProvider);
        var abyss = masterDataProvider.AbyssOfEpisode(masterInfo.MasterQuestEpisodeId);
        var rewards = QuestRewards.Of(
            masterInfo, play.IsCleared, settled.IsFirstCleared, abyss is not null, settled.FoundRewardGroupIds, masterDataProvider, now, Region);

        var abyssRecord = abyss is null ? null : _abyssLog.Finish(abyss, masterInfo, play, PartyCharacters(), now, Region);
        var rankingEvent = RankingEventOf(masterInfo.MasterQuestEpisodeId, masterDataProvider);
        var members = MembersFor(play, rankingEvent);
        var ranking = SubmitRanking(rankingEvent, masterInfo, play, masterDataProvider, now);
        var tickets = play.IsCleared
            ? _ticketBook.Consume(masterDataProvider.FindPlayLimit(masterInfo.MasterQuestEpisodeId), now, Region)
            : TicketsFor(masterInfo.MasterQuestEpisodeId, masterDataProvider);

        var growth = GrowFrom(play, masterInfo, members, masterDataProvider, now);

        var timeRank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId);
        var clearTimeRank = play.IsCleared ? timeRank?.RankOf(play.ClearTime) ?? 0 : 0;
        var bestTimeRankBefore = settled.Before.ClearCount > 0 ? timeRank?.RankOf(settled.Before.ClearTime) ?? 0 : 0;
        var eventPoints = play.IsCleared
            ? EventPointBonus.Of(
                masterInfo,
                timeRank?.BonusRateOf(clearTimeRank) ?? 0,
                CharacterBonusRateOf(members, masterInfo.MasterQuestEpisodeId, masterDataProvider),
                [.. rewards.Clear, .. settled.IsFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : []],
                settled.Drops.SelectMany(drop => masterDataProvider.QuestRewardsOf(drop.MasterRewardGroupId)))
            : EventPointBonus.None;
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var (granted, masterMemoryGemId) = PayFor(
            consumed, masterInfo, settled.IsFirstCleared, [.. rewards.All, .. eventPoints.Paid], lucre, equipmentLotteryService, masterDataProvider, now);

        RecordMissions(
        [
            .. BattleCounts(play),
            .. play.IsCleared ? QuestClearCounts(play, masterInfo, members, masterDataProvider) : [],
            .. play.IsCleared && play.IsCoop ? CoopClearCounts(masterInfo) : [],
        ]);

        return new QuestFinishOutcome(
            UserId,
            StatusAt(now, masterDataProvider),
            settled.After.ToView(masterInfo),
            settled.IsFirstCleared,
            growth.UserExp,
            growth.UnitExp,
            lucre,
            rewards.Clear,
            granted,
            settled.ShownDropIds,
            [.. growth.Characters.Select(ViewOf)],
            [.. settled.NewMissions.Select(mission => mission.MasterQuestMissionId)])
        {
            MasterMemoryGemId = masterMemoryGemId,
            TowerClearRewardIds = [.. rewards.TowerFloors.Select(floor => floor.Id)],
            Abyss = abyssRecord,
            AbyssClearRewardIds = [.. rewards.AbyssFloors.Select(floor => floor.Id)],
            PartyMembers = [.. MembersFor(play, rankingEvent).Select(member => member with
            {
                IsLinkLevelUp = !member.IsSupport
                    && growth.Bonds.LeveledUpIdentityIds.Contains(IdentityOf(member.MasterCharacterId, masterDataProvider)),
            })],
            Bonds = growth.Bonds,
            ClearTimeRank = clearTimeRank,
            IsClearTimeRankUp = clearTimeRank > bestTimeRankBefore,
            EventPoints = eventPoints,
            Tickets = tickets,
            Ranking = ranking,
            RankingEntrant = ranking is null ? null : RankingEntrantOf(ranking.MasterEventId),
            OwnedWeapons = OwnedWeaponsOf(masterDataProvider),
            CoopRoomId = coopRoomId,
        };
    }

    private IReadOnlyList<QuestPartyMember> MembersFor(QuestPlay play, EventMasterInfo? rankingEvent) =>
        play.IsCoop ? _partyBook.CoopMembers(AllCharacters()) : MembersFor(rankingEvent);

    private static IReadOnlyList<MissionCount> CoopClearCounts(QuestChapterMasterInfo masterInfo) =>
    [
        new MissionCount(MissionTypes.QuestMultiPlay, 1),
        new MissionCount(MissionTypes.QuestChapterMultiPlay, 1, mission => mission.ConditionA == masterInfo.MasterQuestChapterId),
    ];

    private QuestGrowth GrowFrom(
        QuestPlay play, QuestChapterMasterInfo masterInfo, IReadOnlyList<QuestPartyMember> members, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var unitExp = play.IsCleared && !play.IsIgnoreExp ? masterInfo.RewardUnitExp : 0;
        var characters = GrowParty(members, unitExp, masterDataProvider);
        var bonds = GrowBonds(members, play.IsCleared, masterDataProvider);
        var userExp = play.IsCleared ? masterInfo.RewardUserExp : 0;
        GainRankExp(userExp, masterDataProvider, now);

        return new QuestGrowth(userExp, unitExp, characters, bonds);
    }

    private static IEnumerable<Balance> ItemsConsumedIn(QuestPlay play, QuestBattle? battle)
    {
        static bool IsBoost(long id) => id is Balances.CuriousCookieItemId or Balances.AmpleIncenseItemId;

        var items = play.UsedItems.Where(item => !IsBoost(item.MasterId));
        if (!play.IsCleared || battle is null || battle.MasterQuestChapterId != play.MasterQuestChapterId)
        {
            return items;
        }

        return items.Concat(battle.BoostItemIds.Where(IsBoost).Distinct().Select(id => new Balance(id, 1)));
    }

    private (GrantedRewards Granted, long MasterMemoryGemId) PayFor(
        IEnumerable<Balance> consumed,
        QuestChapterMasterInfo masterInfo,
        bool isFirstCleared,
        IReadOnlyList<QuestRewardMasterInfo> rewards,
        int lucre,
        IEquipmentLotteryService equipmentLotteryService,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now)
    {
        var usedItems = _wallet.UseItems(consumed);
        var tutorialItems = ReceiveTutorialGifts();
        List<GiftRecord> chestGifts =
        [
            .. rewards
                .Where(reward => reward.IsGift)
                .Select(reward => _giftBox.Send(reward.RewardType, reward.RewardItemId, reward.Quantity, GiftReasons.TreasureChest, now)),
        ];
        var granted = Grant([.. rewards.Where(reward => !reward.IsGift)], lucre, equipmentLotteryService, masterDataProvider, now);
        var (episodeMemoryGems, heldEpisodeMemoryGems) = isFirstCleared && masterInfo.MasterMemoryGemId > 0
            ? KeepMemoryGems([new Balance(masterInfo.MasterMemoryGemId, 1)], masterDataProvider, now)
            : ([], []);

        return (
            granted with
            {
                Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)],
                MemoryGems = [.. granted.MemoryGems, .. episodeMemoryGems],
                Gifts = [.. granted.Gifts, .. heldEpisodeMemoryGems, .. chestGifts],
            },
            episodeMemoryGems.Count + heldEpisodeMemoryGems.Count > 0 ? masterInfo.MasterMemoryGemId : 0);
    }

    private int CharacterBonusRateOf(IReadOnlyList<QuestPartyMember> members, long masterQuestEpisodeId, IMasterDataProvider masterDataProvider)
    {
        var characters = members
            .Where(member => !member.IsSupport && member.CharacterId.Length > 0)
            .Select(member => CharacterOf(member.CharacterId))
            .ToList();
        var bonuses = masterDataProvider.QuestBonusesOf(masterQuestEpisodeId)
            .Where(bonus => characters.Any(character => IsBonusFor(bonus, character)))
            .OrderByDescending(bonus => bonus.Ratio)
            .Take((int)masterDataProvider.DefineValueOf(Defines.EventPointBonusMaxCharacters))
            .ToList();

        return characters.Sum(character => bonuses.FirstOrDefault(bonus => IsBonusFor(bonus, character))?.Rate ?? 0);
    }

    private static bool IsBonusFor(QuestBonusMasterInfo bonus, CharacterRecord character) =>
        bonus.MasterCharacterId == character.MasterCharacterId && bonus.LimitBreakCount == character.LimitBreakCount;

    private void EnsureEventOpen(long masterQuestEpisodeId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (masterDataProvider.EventOfEpisode(masterQuestEpisodeId) is { } questEvent && !questEvent.Release.IsOpenAt(now, Region))
        {
            throw new GameException(GameErrorType.EventClosed, $"Event {questEvent.MasterEventId} isn't open.");
        }
    }

    private static IReadOnlyList<MissionCount> BattleCounts(QuestPlay play) =>
    [
        new MissionCount(MissionTypes.BattleSkill, play.SkillCount),
        new MissionCount(MissionTypes.BattleSpecialAttack, play.SpecialAttackCount),
        new MissionCount(MissionTypes.BattleMaxCombo, play.MaxCombo, KeepsBest: true),
    ];

    private IReadOnlyList<MissionCount> QuestClearCounts(
        QuestPlay play, QuestChapterMasterInfo masterInfo, IReadOnlyList<QuestPartyMember> members, IMasterDataProvider masterDataProvider)
    {
        var timeRank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId)?.RankOf(play.ClearTime) ?? 0;
        var wearsMemoryGem = members.Any(member => _memoryGemCase.IdWornBy(member.CharacterId).Length > 0);

        return
        [
            new MissionCount(MissionTypes.QuestClear, 1),
            new MissionCount(MissionTypes.QuestEpisodeTypeClear, 1, mission => mission.TargetIdsA.Contains(masterInfo.EpisodeType)),
            new MissionCount(MissionTypes.QuestClearMemoryGem, wearsMemoryGem ? 1 : 0),
            new MissionCount(MissionTypes.QuestClearTimeRank, 1, mission => timeRank >= mission.ConditionA),
            new MissionCount(MissionTypes.QuestChapterClearTimeRank, 1,
                mission => mission.ConditionA == masterInfo.MasterQuestChapterId && timeRank >= mission.ConditionB),
        ];
    }
}
