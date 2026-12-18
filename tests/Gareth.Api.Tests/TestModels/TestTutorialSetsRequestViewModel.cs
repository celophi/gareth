namespace Gareth.Api.Tests.TestModels;

public sealed record TestTutorialSetsRequestViewModel
{
    public List<TestTutorialEntryViewModel>? Tutorials { get; set; }
}
