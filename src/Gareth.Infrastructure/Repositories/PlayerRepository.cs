using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class PlayerRepository(IGameDatabaseProvider database) : IPlayerRepository
{
    public async Task<Player> AddIfAbsentAsync(Player player)
    {
        await database.InsertPlayerIfAbsentAsync(Map(player));

        return await GetByNumberAsync(player.Number) ?? player;
    }

    public async Task<Player?> GetByNumberAsync(AccountNumber number)
    {
        var data = await database.GetPlayerByNumberAsync(number.Value);

        return data is null ? null : Unmap(data);
    }

    public async Task<bool> TryUpdateAsync(Player player) => await database.UpdatePlayerAsync(Map(player)) == PlayerSave.Saved;

    public async Task<IReadOnlyList<Player>> ListAsync() =>
        [.. (await database.ListPlayersAsync()).Select(Unmap)];

    private static PlayerDataModel Map(Player player) => new()
    {
        Number = player.Number.Value,
        Name = player.Profile.Name,
        Comment = player.Profile.Comment,
        Gender = (int)player.Profile.Gender,
        FavoriteMasterCharacterId = player.Profile.FavoriteMasterCharacterId,
        TitleIds = [.. player.Profile.TitleIds],
        Missions = [.. player.MissionRecords.Select(mission => new MissionDataModel
        {
            MasterMissionId = mission.MasterMissionId,
            Count = mission.Count,
            Status = (int)mission.Status,
        })],
        BingoSheets = [.. player.BingoSheets.Select(sheet => new BingoSheetDataModel
        {
            MasterBingoMissionSheetId = sheet.MasterBingoMissionSheetId,
            LineCount = sheet.LineCount,
        })],
        MissionsSeenAt = player.MissionsSeenAt?.ToUnixTimeSeconds(),
        CompletedTutorialIds = [.. player.CompletedTutorialIds],
        Characters = [.. player.Characters.Select(character => new CharacterDataModel
        {
            CharacterId = character.CharacterId,
            MasterCharacterId = character.MasterCharacterId,
            Rarity = character.Rarity,
            Level = character.Level,
            Exp = character.Exp,
            MasterWeaponId = character.MasterWeaponId,
            RegisteredAt = character.RegisteredAt.ToUnixTimeSeconds(),
            StatusItems = Map(character.StatusItems),
            StrategyIds = [.. character.StrategyIds],
            IsLocked = character.IsLocked,
            LimitBreakCount = character.LimitBreakCount,
        })],
        Parties = player.Parties is null ? null : [.. player.Parties.Select(party => new PartyDataModel
        {
            PartyId = party.PartyId,
            Slots = [.. party.Slots.Select(slot => new PartySlotDataModel
            {
                MainCharacterId = slot.MainCharacterId,
                SubCharacterId = slot.SubCharacterId,
                MainScore = slot.MainScore,
                SubScore = slot.SubScore,
            })],
            MasterItemIds = [.. party.MasterItemIds],
            MasterUserTitleId = party.MasterUserTitleId,
            MasterUserTitleIdForEfficacy = party.MasterUserTitleIdForEfficacy,
            Score = party.Score,
        })],
        SelectedPartyId = player.SelectedPartyId,
        MultiParties = player.MultiParties is null ? null : [.. player.MultiParties.Select(party => new MultiPartyDataModel
        {
            PartyId = party.PartyId,
            Slots = [.. party.Slots.Select(slot => new MultiPartySlotDataModel { CharacterId = slot.CharacterId, Score = slot.Score })],
            MasterItemIds = [.. party.MasterItemIds],
            MasterUserTitleId = party.MasterUserTitleId,
            MasterUserTitleIdForEfficacy = party.MasterUserTitleIdForEfficacy,
            Score = party.Score,
        })],
        SelectedMultiPartyId = player.SelectedMultiPartyId,
        SupportSlots = player.SupportSlots is null ? null : [.. player.SupportSlots.Select(slot => new SupportPartySlotDataModel
        {
            Attribute = slot.Attribute,
            CharacterId = slot.CharacterId,
            Score = slot.Score,
        })],
        QuestChapters = [.. player.QuestChapters.Select(chapter => new QuestChapterDataModel
        {
            MasterQuestChapterId = chapter.MasterQuestChapterId,
            PlayCount = chapter.PlayCount,
            ClearCount = chapter.ClearCount,
            ClearTime = chapter.ClearTime,
            TreasureChestIds = [.. chapter.MasterTreasureChestIds],
            ClearedMissionIds = [.. chapter.ClearedMasterQuestMissionIds],
        })],
        Lotteries = [.. player.Lotteries.Select(lottery => new LotteryDataModel
        {
            MasterLotteryId = lottery.MasterLotteryId,
            DrawCount = lottery.DrawCount,
            DailyDrawCount = lottery.DailyDrawCount,
            LastDrawAt = lottery.LastDrawAt.ToUnixTimeSeconds(),
            RegisteredAt = lottery.RegisteredAt.ToUnixTimeSeconds(),
            Step = lottery.Step,
            Point = lottery.Point,
        })],
        CharacterSequence = player.CharacterSeq,
        Equipments = [.. player.Equipments.Select(equipment => new EquipmentDataModel
        {
            EquipmentId = equipment.EquipmentId,
            MasterEquipmentId = equipment.MasterEquipmentId,
            Rarity = equipment.Rarity,
            Level = equipment.Level,
            Exp = equipment.Exp,
            MasterEquipmentMainOptionId = equipment.MasterEquipmentMainOptionId,
            SubOptions = [.. equipment.SubOptions.Select(subOption => new EquipmentSubOptionDataModel
            {
                MasterEquipmentSubOptionId = subOption.MasterEquipmentSubOptionId,
                Value = subOption.Value,
                ValueUpCount = subOption.ValueUpCount,
                IsDefault = subOption.IsDefault,
                IsHighStatus = subOption.IsHighStatus,
            })],
            CharacterId = equipment.CharacterId,
            IsLocked = equipment.IsLocked,
            RegisteredAt = equipment.RegisteredAt.ToUnixTimeSeconds(),
        })],
        EquipmentSequence = player.EquipmentSeq,
        MemoryGems = [.. player.MemoryGems.Select(gem => new MemoryGemDataModel
        {
            MemoryGemId = gem.MemoryGemId,
            MasterMemoryGemId = gem.MasterMemoryGemId,
            Exp = gem.Exp,
            Level = gem.Level,
            LimitBreakCount = gem.LimitBreakCount,
            CharacterId = gem.CharacterId,
            IsLocked = gem.IsLocked,
            RegisteredAt = gem.RegisteredAt.ToUnixTimeSeconds(),
        })],
        MemoryGemSequence = player.MemoryGemSeq,
        Items = Map(player.Items),
        Points = Map(player.Points),
        ManaBoards = [.. player.ManaBoards.Select(board => new ManaBoardDataModel
        {
            CharacterId = board.CharacterId,
            UnlockedPanelIds = [.. board.UnlockedPanelIds],
        })],
        QuestBattle = player.QuestBattle is not { } battle ? null : new QuestBattleDataModel
        {
            MasterQuestChapterId = battle.MasterQuestChapterId,
            Enemies = [.. battle.Enemies.Select(enemy => new QuestEnemyDropsDataModel
            {
                EnemyId = enemy.EnemyId,
                MasterQuestDropIds = [.. enemy.MasterQuestDropIds],
            })],
            ContinueCount = battle.ContinueCount,
        },
        LastPaidQuestDrops = player.LastPaidQuestDrops is not { } paid ? null : new PaidQuestDropsDataModel
        {
            MasterQuestChapterId = paid.MasterQuestChapterId,
            MasterQuestDropIds = [.. paid.MasterQuestDropIds],
        },
        LoginBonuses = [.. player.LoginBonuses.Select(loginBonus => new LoginBonusDataModel
        {
            MasterLoginBonusId = loginBonus.MasterLoginBonusId,
            LastReceivedLap = loginBonus.LastReceivedLap,
            LastReceivedDay = loginBonus.LastReceivedDay,
            LastReceivedAt = loginBonus.LastReceivedAt.ToUnixTimeSeconds(),
        })],
        Gems = player.Gems,
        Region = player.Region.Code,
        RankExp = player.Rank.Exp,
        RankLevel = player.Rank.Level,
        ExtendCharacterCount = player.Extensions.Characters,
        ExtendMemoryGemCount = player.Extensions.MemoryGems,
        ExtendEquipmentCount = player.Extensions.Equipments,
        StarterCharacters = [.. player.StarterProgress.Select(progress => new CharacterDataModel
        {
            CharacterId = progress.CharacterId,
            Level = progress.Level,
            Exp = progress.Exp,
            StatusItems = Map(progress.StatusItems),
            MasterWeaponId = progress.MasterWeaponId,
            StrategyIds = [.. progress.StrategyIds],
            IsLocked = progress.IsLocked,
            Rarity = progress.Rarity,
            LimitBreakCount = progress.LimitBreakCount,
        })],
        Stamina = Map(player.StoredStamina),
        EventStamina = Map(player.StoredEventStamina),
        Weapons = [.. player.KeptWeapons.Select(weapon => new WeaponDataModel
        {
            MasterWeaponId = weapon.MasterWeaponId,
            RegisteredAt = weapon.RegisteredAt.ToUnixTimeSeconds(),
        })],
        Gifts = [.. player.Gifts.Select(gift => new GiftDataModel
        {
            GiftId = gift.GiftId,
            RewardType = gift.RewardType,
            ItemId = gift.ItemId,
            ItemCount = gift.ItemCount,
            MasterReasonId = gift.MasterReasonId,
            RegisteredAt = gift.RegisteredAt.ToUnixTimeSeconds(),
            ReceivedAt = gift.ReceivedAt?.ToUnixTimeSeconds(),
        })],
        Exchanges = [.. player.Exchanges.Select(exchange => new ExchangeDataModel
        {
            MasterExchangeItemId = exchange.MasterExchangeItemId,
            Count = exchange.Count,
            CountedAt = exchange.CountedAt.ToUnixTimeSeconds(),
        })],
        RegisteredAt = player.RegisteredAt.ToUnixTimeSeconds(),
        Abysses = [.. player.StoredAbyssRecords.Select(abyss => new AbyssDataModel
        {
            MasterAbyssId = abyss.MasterAbyssId,
            IsChallenging = abyss.IsChallenging,
            IsSectionStarted = abyss.IsSectionStarted,
            ClearedSectionQuestNumber = abyss.ClearedSectionQuestNumber,
            BossDamage = abyss.BossDamage,
            QuestStage = abyss.QuestStage,
            MaxMasterQuestChapterId = abyss.MaxMasterQuestChapterId,
            CursorMasterQuestChapterId = abyss.CursorMasterQuestChapterId,
            CheckpointMasterQuestChapterId = abyss.CheckpointMasterQuestChapterId,
            StartedAt = abyss.StartedAt?.ToUnixTimeSeconds(),
            ChallengeCount = abyss.ChallengeCount,
            RecoveryChallengeCount = abyss.RecoveryChallengeCount,
            DailyRecoveryChallengeCount = abyss.DailyRecoveryChallengeCount,
            LastChallengedAt = abyss.LastChallengedAt?.ToUnixTimeSeconds(),
            LastRecoveredAt = abyss.LastRecoveredAt?.ToUnixTimeSeconds(),
            Characters = [.. abyss.Characters.Select(character => new AbyssCharacterDataModel
            {
                CharacterId = character.CharacterId,
                MasterCharacterId = character.MasterCharacterId,
                UseCount = character.UseCount,
            })],
        })],
        Version = player.Version,
    };

    private static List<BalanceDataModel> Map(Balances balances) => Map(balances.All);

    private static List<BalanceDataModel> Map(IReadOnlyList<Balance> balances) =>
        [.. balances.Select(balance => new BalanceDataModel { MasterId = balance.MasterId, Quantity = balance.Quantity })];

    private static Balance Unmap(BalanceDataModel balance) => new(balance.MasterId, balance.Quantity);

    private static StaminaDataModel? Map(StaminaGauge? gauge) => gauge is null
        ? null
        : new StaminaDataModel
        {
            Quantity = gauge.Quantity,
            LastUpdatedAt = gauge.LastUpdatedAt.ToUnixTimeSeconds(),
            RecoveryCountByGem = gauge.RecoveryCountByGem,
            RecoveryCountByItem = gauge.RecoveryCountByItem,
            LastRecoveredAt = gauge.LastRecoveredAt?.ToUnixTimeSeconds(),
        };

    private static StaminaGauge? Unmap(StaminaDataModel? stamina) => stamina is null
        ? null
        : new StaminaGauge(
            stamina.Quantity,
            DateTimeOffset.FromUnixTimeSeconds(stamina.LastUpdatedAt),
            stamina.RecoveryCountByGem,
            stamina.RecoveryCountByItem,
            stamina.LastRecoveredAt is { } recoveredAt ? DateTimeOffset.FromUnixTimeSeconds(recoveredAt) : null);

    private static Player Unmap(PlayerDataModel data) => Player.Reconstitute(
        AccountNumber.From(data.Number),
        new PlayerProfile(data.Name, data.Comment, (Gender)data.Gender, data.FavoriteMasterCharacterId) { TitleIds = data.TitleIds },
        new TutorialLog(data.CompletedTutorialIds),
        GameRegion.FromCode(data.Region) ?? GameRegion.Americas,
        new UserRank(data.RankExp, Math.Max(1, data.RankLevel)),
        DateTimeOffset.FromUnixTimeSeconds(data.RegisteredAt),
        new Wallet(data.Gems, data.Items.Select(Unmap), data.Points.Select(Unmap)),
        ArmoryOf(data),
        RosterOf(data),
        PartyBookOf(data),
        QuestLogOf(data),
        new StaminaBars(Unmap(data.Stamina), Unmap(data.EventStamina)),
        GiftBoxOf(data),
        new LotteryBook(
            data.Lotteries.Select(lottery => new LotteryRecord(
                lottery.MasterLotteryId,
                lottery.DrawCount,
                DateTimeOffset.FromUnixTimeSeconds(lottery.LastDrawAt),
                DateTimeOffset.FromUnixTimeSeconds(lottery.RegisteredAt),
                lottery.DailyDrawCount,
                lottery.Step,
                lottery.Point))),
        new ExchangeLedger(
            data.Exchanges.Select(exchange => new ExchangeRecord(
                exchange.MasterExchangeItemId, exchange.Count, DateTimeOffset.FromUnixTimeSeconds(exchange.CountedAt)))),
        new LoginBonusCalendar(
            data.LoginBonuses.Select(loginBonus => new LoginBonusRecord(
                loginBonus.MasterLoginBonusId,
                loginBonus.LastReceivedLap,
                loginBonus.LastReceivedDay,
                DateTimeOffset.FromUnixTimeSeconds(loginBonus.LastReceivedAt)))),
        new MemoryGemCase(
            data.MemoryGems.Select(gem => new MemoryGemRecord(
                gem.MemoryGemId,
                gem.MasterMemoryGemId,
                gem.Exp,
                gem.Level,
                gem.LimitBreakCount,
                gem.CharacterId,
                gem.IsLocked,
                DateTimeOffset.FromUnixTimeSeconds(gem.RegisteredAt))),
            data.MemoryGemSequence),
        new MissionLog(
            data.Missions.Select(mission => new MissionRecord(mission.MasterMissionId, mission.Count, (MissionStatus)mission.Status)),
            data.BingoSheets.Select(sheet => new BingoSheetRecord(sheet.MasterBingoMissionSheetId, sheet.LineCount)),
            data.MissionsSeenAt is { } seenAt ? DateTimeOffset.FromUnixTimeSeconds(seenAt) : null),
        data.Version,
        new AbyssLog(data.Abysses.Select(abyss => new AbyssRecord(
            abyss.MasterAbyssId,
            abyss.IsChallenging,
            abyss.IsSectionStarted,
            abyss.ClearedSectionQuestNumber,
            abyss.BossDamage,
            abyss.QuestStage,
            abyss.MaxMasterQuestChapterId,
            abyss.CursorMasterQuestChapterId,
            abyss.CheckpointMasterQuestChapterId,
            TimeOf(abyss.StartedAt),
            abyss.ChallengeCount,
            abyss.RecoveryChallengeCount,
            abyss.DailyRecoveryChallengeCount,
            TimeOf(abyss.LastChallengedAt),
            TimeOf(abyss.LastRecoveredAt),
            [.. abyss.Characters.Select(character => new AbyssCharacterUse(character.CharacterId, character.MasterCharacterId, character.UseCount))]))));

    private static DateTimeOffset? TimeOf(long? unixSeconds) => unixSeconds is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    private static Armory ArmoryOf(PlayerDataModel data) => new(
        data.Equipments.Select(equipment => new EquipmentRecord(
            equipment.EquipmentId,
            equipment.MasterEquipmentId,
            equipment.Rarity,
            equipment.Level,
            equipment.Exp,
            equipment.MasterEquipmentMainOptionId,
            equipment.SubOptions.Select(subOption => new EquipmentSubOption(
                subOption.MasterEquipmentSubOptionId,
                subOption.Value,
                subOption.ValueUpCount,
                subOption.IsDefault,
                subOption.IsHighStatus)).ToList(),
            equipment.CharacterId,
            equipment.IsLocked,
            DateTimeOffset.FromUnixTimeSeconds(equipment.RegisteredAt))),
        data.EquipmentSequence);

    private static QuestLog QuestLogOf(PlayerDataModel data) => new(
        data.QuestChapters.Select(chapter => new QuestChapterRecord(
            chapter.MasterQuestChapterId,
            chapter.PlayCount,
            chapter.ClearCount,
            chapter.ClearTime,
            chapter.ClearedMissionIds,
            chapter.TreasureChestIds)),
        data.QuestBattle is null ? null : new QuestBattle(
            data.QuestBattle.MasterQuestChapterId,
            [.. data.QuestBattle.Enemies.Select(enemy => new QuestEnemyDrops(enemy.EnemyId, enemy.MasterQuestDropIds))],
            data.QuestBattle.ContinueCount),
        data.LastPaidQuestDrops is null
            ? null
            : new PaidQuestDrops(data.LastPaidQuestDrops.MasterQuestChapterId, data.LastPaidQuestDrops.MasterQuestDropIds));

    private static GiftBox GiftBoxOf(PlayerDataModel data) => new(
        data.Gifts.Select(gift => new GiftRecord(
            gift.GiftId,
            gift.RewardType,
            gift.ItemId,
            gift.ItemCount,
            gift.MasterReasonId,
            DateTimeOffset.FromUnixTimeSeconds(gift.RegisteredAt),
            gift.ReceivedAt is { } receivedAt ? DateTimeOffset.FromUnixTimeSeconds(receivedAt) : null)),
        new PossessionExtensions(data.ExtendCharacterCount, data.ExtendMemoryGemCount, data.ExtendEquipmentCount));

    private static Roster RosterOf(PlayerDataModel data) => new(
        data.Characters.Select(character => new CharacterRecord(
            character.CharacterId,
            character.MasterCharacterId,
            character.Rarity,
            character.Level,
            character.Exp,
            character.MasterWeaponId,
            DateTimeOffset.FromUnixTimeSeconds(character.RegisteredAt))
        {
            StatusItems = [.. character.StatusItems.Select(Unmap)],
            StrategyIds = character.StrategyIds,
            IsLocked = character.IsLocked,
            LimitBreakCount = character.LimitBreakCount,
        }),
        data.StarterCharacters.Select(starter => new CharacterProgress(
            starter.CharacterId, starter.Level, starter.Exp, [.. starter.StatusItems.Select(Unmap)])
        {
            MasterWeaponId = starter.MasterWeaponId,
            StrategyIds = starter.StrategyIds,
            IsLocked = starter.IsLocked,
            Rarity = starter.Rarity,
            LimitBreakCount = starter.LimitBreakCount,
        }),
        data.CharacterSequence,
        data.Weapons.Select(weapon => new PlayerWeapon(weapon.MasterWeaponId, DateTimeOffset.FromUnixTimeSeconds(weapon.RegisteredAt))),
        data.ManaBoards.Select(board => new ManaBoard(board.CharacterId, board.UnlockedPanelIds)));

    private static PartyBook PartyBookOf(PlayerDataModel data) => new(
        data.Parties is null ? null : [.. data.Parties.Select(party => new Party(
            party.PartyId,
            party.Slots.Select(slot => new PartySlot(
                slot.MainCharacterId,
                slot.SubCharacterId,
                slot.MainScore,
                slot.SubScore)).ToList(),
            party.MasterItemIds,
            party.MasterUserTitleId,
            party.MasterUserTitleIdForEfficacy,
            party.Score))],
        data.SelectedPartyId,
        data.MultiParties is null ? null : [.. data.MultiParties.Select(party => new MultiParty(
            party.PartyId,
            [.. party.Slots.Select(slot => new MultiPartySlot(slot.CharacterId, slot.Score))],
            party.MasterItemIds,
            party.MasterUserTitleId,
            party.MasterUserTitleIdForEfficacy,
            party.Score))],
        data.SelectedMultiPartyId,
        data.SupportSlots is null ? null : [.. data.SupportSlots.Select(slot => new SupportPartySlot(slot.Attribute, slot.CharacterId, slot.Score))]);
}
