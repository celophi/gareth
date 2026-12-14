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

    public Task UpdateAsync(Player player) => database.UpdatePlayerAsync(Map(player));

    public async Task<IReadOnlyList<Player>> ListAsync() =>
        [.. (await database.ListPlayersAsync()).Select(Unmap)];

    private static PlayerDataModel Map(Player player) => new()
    {
        Number = player.Number.Value,
        Name = player.Profile.Name,
        Comment = player.Profile.Comment,
        Gender = (int)player.Profile.Gender,
        FavoriteMasterCharacterId = player.Profile.FavoriteMasterCharacterId,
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
        QuestChapters = [.. player.QuestChapters.Select(chapter => new QuestChapterDataModel
        {
            MasterQuestChapterId = chapter.MasterQuestChapterId,
            PlayCount = chapter.PlayCount,
            ClearCount = chapter.ClearCount,
            ClearTime = chapter.ClearTime,
        })],
        Lotteries = [.. player.Lotteries.Select(lottery => new LotteryDataModel
        {
            MasterLotteryId = lottery.MasterLotteryId,
            DrawCount = lottery.DrawCount,
            DailyDrawCount = lottery.DailyDrawCount,
            LastDrawAt = lottery.LastDrawAt.ToUnixTimeSeconds(),
            RegisteredAt = lottery.RegisteredAt.ToUnixTimeSeconds(),
        })],
        CharacterSequence = player.CharacterSeq,
        RegisteredAt = player.RegisteredAt.ToUnixTimeSeconds(),
    };

    private static Player Unmap(PlayerDataModel data) => Player.Reconstitute(
        AccountNumber.From(data.Number),
        new PlayerProfile(data.Name, data.Comment, (Gender)data.Gender, data.FavoriteMasterCharacterId),
        data.CompletedTutorialIds,
        data.Characters.Select(character => new CharacterRecord(
            character.CharacterId,
            character.MasterCharacterId,
            character.Rarity,
            character.Level,
            character.Exp,
            character.MasterWeaponId,
            DateTimeOffset.FromUnixTimeSeconds(character.RegisteredAt))),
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
        data.QuestChapters.Select(chapter => new QuestChapterRecord(
            chapter.MasterQuestChapterId, chapter.PlayCount, chapter.ClearCount, chapter.ClearTime)),
        data.Lotteries.Select(lottery => new LotteryRecord(
            lottery.MasterLotteryId,
            lottery.DrawCount,
            DateTimeOffset.FromUnixTimeSeconds(lottery.LastDrawAt),
            DateTimeOffset.FromUnixTimeSeconds(lottery.RegisteredAt),
            lottery.DailyDrawCount)),
        data.CharacterSequence,
        DateTimeOffset.FromUnixTimeSeconds(data.RegisteredAt));
}
