using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int MostDefeatsPaid = QuestLog.MostDefeatsPaid;

    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) => _questLog.ChapterAt(masterQuestChapterId);

    public QuestBattle StartQuest(
        long masterQuestChapterId,
        IReadOnlyList<QuestEnemy> enemies,
        IMasterDataProvider masterDataProvider,
        IRandomProvider randomProvider,
        bool isRetry,
        bool chargesStamina,
        DateTimeOffset now)
    {
        var chapter = masterDataProvider.GetQuestChapter(masterQuestChapterId);
        if (!isRetry)
        {
            EnsureEventOpen(chapter.MasterQuestEpisodeId, masterDataProvider, now);
            _ticketBook.EnsureLeft(masterDataProvider.FindPlayLimit(chapter.MasterQuestEpisodeId), now, Region);
        }

        if (chargesStamina && !isRetry)
        {
            ChargeStamina(chapter, masterDataProvider, now);
        }

        return _questLog.BeginBattle(masterQuestChapterId, enemies, DropTrialsRatioOf(chapter, masterDataProvider, now), masterDataProvider, randomProvider);
    }

    private int DropTrialsRatioOf(QuestChapterMasterInfo chapter, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        masterDataProvider.QuestCampaignsOf(chapter.MasterQuestChapterId, chapter.MasterQuestEpisodeId)
            .Where(campaign => campaign.Release.IsOpenAt(now, Region))
            .Select(campaign => campaign.DropTrialsRatio)
            .DefaultIfEmpty(QuestCampaignMasterInfo.FullRatio)
            .Max();

    public QuestContinueOutcome ContinueQuest(IMasterDataProvider masterDataProvider)
    {
        var masterInfo = masterDataProvider.GetQuestChapter(_questLog.Battle?.MasterQuestChapterId ?? 0);
        var battle = _questLog.Continue(masterInfo);
        _wallet.SpendGems(masterInfo.ContinueGemAmount, $"Continuing chapter {masterInfo.MasterQuestChapterId}");

        return new QuestContinueOutcome(masterInfo.MaxContinueCount - battle.ContinueCount, Gems);
    }

    public void CancelQuest() => _questLog.AbandonBattle();

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService, DateTimeOffset now)
    {
        var continues = _questLog.ContinuesUsedIn(play.MasterQuestChapterId);
        var recordBefore = QuestChapterAt(play.MasterQuestChapterId);
        var (drops, shownDropIds) = _questLog.SettleDrops(play, masterDataProvider);
        _questLog.RecordPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = _questLog.OpenTreasureChests(play, masterDataProvider);
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var newMissions = _questLog.AchieveMissions(play, continues, masterInfo, masterDataProvider);
        var record = QuestChapterAt(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var abyss = masterDataProvider.AbyssOfEpisode(masterInfo.MasterQuestEpisodeId);
        var rewards = QuestRewards.Of(
            masterInfo,
            play.IsCleared,
            isFirstCleared,
            abyss is not null,
            [
                .. newTreasureChests.Select(chest => chest.MasterRewardGroupId),
                .. drops.Select(drop => drop.MasterRewardGroupId),
                .. newMissions.Select(mission => mission.MasterRewardGroupId),
            ],
            masterDataProvider,
            now,
            Region);
        var abyssRecord = abyss is null ? null : _abyssLog.Finish(abyss, masterInfo, play, PartyCharacters(), now, Region);
        var rankingEvent = RankingEventOf(masterInfo.MasterQuestEpisodeId, masterDataProvider);
        var members = MembersFor(rankingEvent);
        var ranking = SubmitRanking(rankingEvent, masterInfo, play, masterDataProvider, now);
        var tickets = play.IsCleared
            ? _ticketBook.Consume(masterDataProvider.FindPlayLimit(masterInfo.MasterQuestEpisodeId), now, Region)
            : TicketsFor(masterInfo.MasterQuestEpisodeId, masterDataProvider);
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var unitExp = play.IsCleared && !play.IsIgnoreExp ? masterInfo.RewardUnitExp : 0;
        var grownCharacters = GrowParty(members, unitExp, masterDataProvider);
        var bonds = GrowBonds(members, play.IsCleared, masterDataProvider);
        var userExp = play.IsCleared ? masterInfo.RewardUserExp : 0;
        GainRankExp(userExp, masterDataProvider, now);
        var usedItems = _wallet.UseItems(play.UsedItems);
        var tutorialItems = ReceiveTutorialGifts();
        var timeRank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId);
        var clearTimeRank = play.IsCleared ? timeRank?.RankOf(play.ClearTime) ?? 0 : 0;
        var bestTimeRankBefore = recordBefore.ClearCount > 0 ? timeRank?.RankOf(recordBefore.ClearTime) ?? 0 : 0;
        var eventPoints = play.IsCleared
            ? EventPointBonus.Of(
                masterInfo,
                timeRank?.BonusRateOf(clearTimeRank) ?? 0,
                CharacterBonusRateOf(members, masterInfo.MasterQuestEpisodeId, masterDataProvider),
                [.. rewards.Clear, .. isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : []],
                drops.SelectMany(drop => masterDataProvider.QuestRewardsOf(drop.MasterRewardGroupId)))
            : EventPointBonus.None;
        var granted = Grant([.. rewards.All, .. eventPoints.Paid], lucre, equipmentLotteryService, masterDataProvider, now);
        var (episodeMemoryGems, heldEpisodeMemoryGems) = isFirstCleared && masterInfo.MasterMemoryGemId > 0
            ? KeepMemoryGems([new Balance(masterInfo.MasterMemoryGemId, 1)], masterDataProvider, now)
            : ([], []);
        RecordMissions([.. BattleCounts(play), .. play.IsCleared ? QuestClearCounts(play, masterInfo, members, masterDataProvider) : []]);

        return new QuestFinishOutcome(
            UserId,
            StatusAt(now, masterDataProvider),
            record.ToView(masterInfo),
            isFirstCleared,
            userExp,
            unitExp,
            lucre,
            rewards.Clear,
            granted with
            {
                Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)],
                MemoryGems = [.. granted.MemoryGems, .. episodeMemoryGems],
                Gifts = [.. granted.Gifts, .. heldEpisodeMemoryGems],
            },
            shownDropIds,
            [.. grownCharacters.Select(ViewOf)],
            [.. newMissions.Select(mission => mission.MasterQuestMissionId)])
        {
            MasterMemoryGemId = episodeMemoryGems.Count + heldEpisodeMemoryGems.Count > 0 ? masterInfo.MasterMemoryGemId : 0,
            TowerClearRewardIds = [.. rewards.TowerFloors.Select(floor => floor.Id)],
            Abyss = abyssRecord,
            AbyssClearRewardIds = [.. rewards.AbyssFloors.Select(floor => floor.Id)],
            PartyMembers = [.. MembersFor(rankingEvent).Select(member => member with
            {
                IsLinkLevelUp = !member.IsSupport
                    && bonds.LeveledUpIdentityIds.Contains(IdentityOf(member.MasterCharacterId, masterDataProvider)),
            })],
            Bonds = bonds,
            ClearTimeRank = clearTimeRank,
            IsClearTimeRankUp = clearTimeRank > bestTimeRankBefore,
            EventPoints = eventPoints,
            Tickets = tickets,
            Ranking = ranking,
            RankingEntrant = ranking is null ? null : RankingEntrantOf(ranking.MasterEventId),
            Weapons = Weapons,
            WeaponLevels = WeaponLevels(masterDataProvider),
        };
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
        ];
    }
}
