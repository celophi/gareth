using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class ProjectReferenceAnalyzerTests
{
    private readonly ProjectReferenceAnalyzer _analyzer = new();

    [Theory(DisplayName = "Project reference analyzer should report ")]
    [InlineData("the application using what the dashboard shares", "Gareth.Application", "Gareth.Shared", "'Gareth.Application' references 'Gareth.Shared'. It may reference only Gareth.Domain.")]
    [InlineData("the application using MongoDB's project", "Gareth.Application", "Gareth.Infrastructure", "'Gareth.Application' references 'Gareth.Infrastructure'. It may reference only Gareth.Domain.")]
    [InlineData("the domain using any project", "Gareth.Domain", "Gareth.Shared", "'Gareth.Domain' references 'Gareth.Shared'. It may reference no other project.")]
    [InlineData("the dashboard using the domain", "Gareth", "Gareth.Domain", "'Gareth' references 'Gareth.Domain'. It may reference only Gareth.Shared.")]
    [InlineData("a project that isn't in the list", "Gareth.Transfers", "Gareth.Domain", "'Gareth.Transfers' isn't in the list of projects. Decide which projects it may reference, and add it to ProjectReferenceAnalyzer.")]
    public async Task Test1(string _, string project, string reference, string message)
    {
        When("I analyze a project with that reference");
        var diagnostics = await AnalyzeAsync(project, reference);

        Then("I expect the reference reported, with what the project may reference");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(message);
    }

    [Theory(DisplayName = "Project reference analyzer should not report ")]
    [InlineData("the application using the domain", "Gareth.Application", "Gareth.Domain", false)]
    [InlineData("the server using what the dashboard shares", "Gareth.Api", "Gareth.Shared", false)]
    [InlineData("a package", "Gareth.Domain", "MongoDB.Driver", false)]
    [InlineData("a test project", "Gareth.Domain.Tests", "Gareth.Infrastructure", true)]
    [InlineData("a project that isn't Gareth's", "Library", "Gareth.Domain", false)]
    public async Task Test2(string _, string project, string reference, bool referenceTestFrameworks)
    {
        When("I analyze a project with that reference");
        var diagnostics = await AnalyzeAsync(project, reference, referenceTestFrameworks);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Project reference analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        When("I analyze an application project that references Gareth.Shared");
        var diagnostics = await AnalyzeAsync("Gareth.Application", "Gareth.Shared");

        Then("I expect an error for rule BSP0025, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0025");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0025");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private Task<IReadOnlyList<Diagnostic>> AnalyzeAsync(string project, string reference, bool referenceTestFrameworks = false) =>
        AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer,
            "public sealed class Book { }",
            externalSource: "namespace Shelves { public class Shelf { } }",
            referenceTestFrameworks: referenceTestFrameworks,
            externalAssemblyName: reference,
            assemblyName: project);
}
