namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestEnemyViewModel
{
    public required long EnemyId { get; init; }

    public required long MasterEnemyId { get; init; }

    public required long MasterQuestDropGroupId { get; init; }

    public required IReadOnlyList<long> MasterQuestDropIds { get; init; }

    public required int Damage { get; init; }

    public required bool IsRandom { get; init; }

    public required int AppearCount { get; init; }

    public required int DefeatCount { get; init; }
}
