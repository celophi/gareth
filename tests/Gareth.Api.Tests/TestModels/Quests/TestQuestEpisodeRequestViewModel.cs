namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestEpisodeRequestViewModel
{
    public long MasterQuestEpisodeId { get; set; }

    public string? Hdr { get; set; }
}
