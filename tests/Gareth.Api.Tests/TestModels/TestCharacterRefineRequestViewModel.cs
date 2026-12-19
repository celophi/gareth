namespace Gareth.Api.Tests.TestModels;

public sealed record TestCharacterRefineRequestViewModel
{
    public string? CharacterId { get; set; }

    public List<TestQuestUsedItemViewModel>? Items { get; set; }

    public List<TestQuestUsedItemViewModel>? StatusItems { get; set; }

    public string? Hdr { get; set; }
}
