namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingScoreViewModel
{
    public required int Rank { get; init; }

    public required long MasterQuestEpisodeId { get; init; }

    public required long MasterQuestChapterId { get; init; }

    public required int GroupId { get; init; }

    public required int TotalScore { get; init; }

    public required int ScorePoint { get; init; }

    public required int ClearBonusPoint { get; init; }

    public required int TimeBonusPoint { get; init; }

    public required int EnemyTotalDamage { get; init; }

    public required int CharacterTotalDamage { get; init; }

    public required int ClearTime { get; init; }

    public required TestRankingScorePartyViewModel? Party { get; init; }

    public required TestUserProfileViewModel? UserProfile { get; init; }
}
