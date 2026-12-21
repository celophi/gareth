using Gareth.Domain.Abysses;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class AbyssLogMapping
{
    public static PlayerDataModel WithAbyssLog(this PlayerDataModel data, Player player) => data with
    {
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
    };

    public static AbyssLog AbyssLogOf(PlayerDataModel data) => new(data.Abysses.Select(abyss => new AbyssRecord(
        abyss.MasterAbyssId,
        abyss.IsChallenging,
        abyss.IsSectionStarted,
        abyss.ClearedSectionQuestNumber,
        abyss.BossDamage,
        abyss.QuestStage,
        abyss.MaxMasterQuestChapterId,
        abyss.CursorMasterQuestChapterId,
        abyss.CheckpointMasterQuestChapterId,
        UnixTime.FromOrNull(abyss.StartedAt),
        abyss.ChallengeCount,
        abyss.RecoveryChallengeCount,
        abyss.DailyRecoveryChallengeCount,
        UnixTime.FromOrNull(abyss.LastChallengedAt),
        UnixTime.FromOrNull(abyss.LastRecoveredAt),
        [.. abyss.Characters.Select(character => new AbyssCharacterUse(character.CharacterId, character.MasterCharacterId, character.UseCount))])));
}
