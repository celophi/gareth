namespace Gareth.Api.Tests.TestModels.Tutorials;

public sealed record TestTutorialSetsRequestViewModel
{
    public List<TestTutorialEntryViewModel>? Tutorials { get; set; }
}
