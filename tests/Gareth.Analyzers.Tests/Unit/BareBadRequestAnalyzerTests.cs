using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class BareBadRequestAnalyzerTests
{
    private const string AspNetCoreSource = """
        namespace Microsoft.AspNetCore.Http
        {
            public interface IResult { }
            public static class TypedResults
            {
                public static IResult BadRequest() => null!;
                public static IResult ValidationProblem(object errors) => null!;
                public static IResult StatusCode(int statusCode) => null!;
                public static IResult Problem(string? detail = null, int? statusCode = null) => null!;
                public static IResult Ok() => null!;
            }
            public static class Results
            {
                public static IResult BadRequest() => null!;
                public static IResult StatusCode(int statusCode) => null!;
            }
            public static class StatusCodes
            {
                public const int Status400BadRequest = 400;
                public const int Status503ServiceUnavailable = 503;
            }
        }
        """;

    private readonly BareBadRequestAnalyzer _analyzer = new();

    [Theory(DisplayName = "Bare bad request analyzer should report an endpoint that refuses with ")]
    [InlineData("TypedResults.BadRequest", "TypedResults.BadRequest()", "TypedResults.BadRequest")]
    [InlineData("Results.BadRequest", "Results.BadRequest()", "Results.BadRequest")]
    [InlineData("a validation problem", "TypedResults.ValidationProblem(new object())", "TypedResults.ValidationProblem")]
    [InlineData("status code 400", "Results.StatusCode(StatusCodes.Status400BadRequest)", "Results.StatusCode")]
    [InlineData("a problem with status 400", """TypedResults.Problem("refused", statusCode: 400)""", "TypedResults.Problem")]
    [InlineData("a method group of BadRequest", "((Func<IResult>)TypedResults.BadRequest)()", "TypedResults.BadRequest")]
    public async Task Test1(string _, string refusal, string reported)
    {
        Given("an endpoint that answers that way");
        var source = Endpoint(refusal);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookEndpoints.cs", externalSource: AspNetCoreSource, referenceTestFrameworks: false, externalAssemblyName: "Microsoft.AspNetCore.Http.Results");

        Then("I expect the refusal reported, naming what it called");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            $"Don't refuse a request with '{reported}'. Throw a GameException with a GameErrorType, so the game gets an error code it knows.");
    }

    [Theory(DisplayName = "Bare bad request analyzer should not report an endpoint that answers with ")]
    [InlineData("an ok result", "TypedResults.Ok()")]
    [InlineData("another status code", "Results.StatusCode(StatusCodes.Status503ServiceUnavailable)")]
    [InlineData("a problem with another status", """TypedResults.Problem("busy", statusCode: 503)""")]
    [InlineData("a problem with no status", """TypedResults.Problem("400 reasons")""")]
    public async Task Test2(string _, string answer)
    {
        Given("an endpoint that answers that way");
        var source = Endpoint(answer);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookEndpoints.cs", externalSource: AspNetCoreSource, referenceTestFrameworks: false, externalAssemblyName: "Microsoft.AspNetCore.Http.Results");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Bare bad request analyzer should report an error at the call that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("an endpoint that refuses with TypedResults.BadRequest");
        var source = Endpoint("TypedResults.BadRequest()");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookEndpoints.cs", externalSource: AspNetCoreSource, referenceTestFrameworks: false, externalAssemblyName: "Microsoft.AspNetCore.Http.Results");

        Then("I expect a single error for rule BSP0012 at the call, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0012");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("TypedResults.BadRequest()");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0012");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Fact(DisplayName = "Bare bad request analyzer should not report a test project")]
    public async Task Test4()
    {
        Given("a stub endpoint that refuses with TypedResults.BadRequest, in a project with a test framework");
        var source = Endpoint("TypedResults.BadRequest()");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookEndpoints.cs", externalSource: AspNetCoreSource, externalAssemblyName: "Microsoft.AspNetCore.Http.Results");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Bare bad request analyzer should not report generated code")]
    public async Task Test5()
    {
        Given("a generated endpoint that refuses with TypedResults.BadRequest");
        var source = Endpoint("TypedResults.BadRequest()");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookEndpoints.g.cs", externalSource: AspNetCoreSource, referenceTestFrameworks: false, externalAssemblyName: "Microsoft.AspNetCore.Http.Results");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Bare bad request analyzer should not report a project without ASP.NET Core")]
    public async Task Test6()
    {
        Given("a class of our own named Results with a BadRequest method, and no ASP.NET Core");
        const string source = """
            public static class Results
            {
                public static string BadRequest() => "refused";
            }

            public static class Books
            {
                public static string Lend() => Results.BadRequest();
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Books.cs", referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string Endpoint(string answer) => $$"""
        using System;
        using Microsoft.AspNetCore.Http;

        public static class BookEndpoints
        {
            public static IResult Lend() => {{answer}};
        }
        """;
}
