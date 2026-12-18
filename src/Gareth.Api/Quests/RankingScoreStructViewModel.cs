namespace Gareth.Api.Quests;

public sealed record RankingScoreStructViewModel(
    int Rank = 0,
    long MasterQuestEpisodeId = 0,
    long MasterQuestChapterId = 0,
    int GroupId = 0,
    int TotalScore = 0,
    int ScorePoint = 0,
    int ClearBonusPoint = 0,
    int TimeBonusPoint = 0,
    int EnemyTotalDamage = 0,
    int CharacterTotalDamage = 0,
    int ClearTime = 0,
    object? Party = null,
    object? UserProfile = null);
