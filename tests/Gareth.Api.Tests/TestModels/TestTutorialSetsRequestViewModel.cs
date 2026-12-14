namespace Gareth.Api.Tests.TestModels;

public record TestTutorialSetsRequestViewModel
{
    public List<TestTutorialEntryViewModel>? Tutorials { get; set; }
}
