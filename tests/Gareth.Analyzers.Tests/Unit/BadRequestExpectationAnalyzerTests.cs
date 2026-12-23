using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class BadRequestExpectationAnalyzerTests
{
    private const string Message =
        "Don't expect a 400 by its status code alone. Check the error the response names, such as with " +
        "ShouldBeTheFollowingServiceExceptionBadRequestAsync, so the test can't pass on a different refusal.";

    private const string StatusCodesSource = """
        namespace Microsoft.AspNetCore.Http
        {
            public static class StatusCodes
            {
                public const int Status400BadRequest = 400;
                public const int Status404NotFound = 404;
            }
        }
        """;

    private readonly BadRequestExpectationAnalyzer _analyzer = new();

    [Theory(DisplayName = "Bad request expectation analyzer should report a Then step that checks a response for a 400 by ")]
    [InlineData("its status, with an assertion helper", """Then("I expect a 400"); _response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);""")]
    [InlineData("its status, cast from the number", """Then("I expect a 400"); Debug.Assert(_response.StatusCode == (HttpStatusCode)400);""")]
    [InlineData("its status, compared as a number", """Then("I expect a 400"); Debug.Assert((int)_response.StatusCode == (int)HttpStatusCode.BadRequest);""")]
    [InlineData("its status, in a later Then step", """Then("I expect a response"); Debug.Assert(_response is not null); Then("I expect a 400"); _response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);""")]
    [InlineData("its status, inside a lambda", """Then("I expect a 400"); Action check = () => _response.ShouldHaveStatusCode(HttpStatusCode.BadRequest); check();""")]
    public async Task Test1(string _, string thenSteps)
    {
        Given("a test whose Then steps check that");
        var source = TestClass(thenSteps);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect the 400 reported once");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(Message);
    }

    [Theory(DisplayName = "Bad request expectation analyzer should not report a test that ")]
    [InlineData("checks a response for another status", """Then("I expect it not found"); _response.ShouldHaveStatusCode(HttpStatusCode.NotFound);""")]
    [InlineData("checks an exception, not a response, for a 400", """Then("I expect the refusal in the error"); Debug.Assert(new HttpRequestException("refused", null, HttpStatusCode.BadRequest).StatusCode == HttpStatusCode.BadRequest);""")]
    [InlineData("sets a 400 up before its Then steps", """Then("I expect it not found"); Debug.Assert(_status != HttpStatusCode.NotFound);""")]
    public async Task Test2(string _, string thenSteps)
    {
        Given("such a test");
        var source = TestClass(thenSteps);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Bad request expectation analyzer should not report a helper that checks for a 400")]
    public async Task Test3()
    {
        Given("a helper method, not a test, that checks a response for a 400");
        var source = TestClass(
            """Then("I expect a refusal"); ShouldBeRefused();""",
            "private void ShouldBeRefused() => _response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Bad request expectation analyzer should report a response checked against ASP.NET Core's 400 status code")]
    public async Task Test4()
    {
        Given("a test that compares a response's status with StatusCodes.Status400BadRequest");
        var source = TestClass(
            """Then("I expect a 400"); Debug.Assert((int)_response.StatusCode == Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest);""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookSpecification.cs", externalSource: StatusCodesSource, externalAssemblyName: "Microsoft.AspNetCore.Http.Abstractions");

        Then("I expect the 400 reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(Message);
    }

    [Fact(DisplayName = "Bad request expectation analyzer should report an error at the 400 that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("a test that checks a response for a 400 by its status");
        var source = TestClass("""Then("I expect a 400"); _response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect a single error for rule BSP0011 at the status, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0011");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("HttpStatusCode.BadRequest");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0011");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Fact(DisplayName = "Bad request expectation analyzer should ignore a project without a test framework")]
    public async Task Test6()
    {
        Given("code that checks a response for a 400, in a project without a test framework");
        const string source = """
            using System.Diagnostics;
            using System.Net;
            using System.Net.Http;

            public class Checks
            {
                public void Check(HttpResponseMessage response) => Debug.Assert(response.StatusCode == HttpStatusCode.BadRequest);
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Checks.cs", referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string TestClass(string thenSteps, string helpers = "") => $$"""
        using System;
        using System.Diagnostics;
        using System.Net;
        using System.Net.Http;
        using static Gareth.Testing.Steps;

        public static class ResponseChecks
        {
            public static void ShouldHaveStatusCode(this HttpResponseMessage response, HttpStatusCode code) => Debug.Assert(response.StatusCode == code);
        }

        public class BookSpecification
        {
            private readonly HttpResponseMessage _response = new();
            private HttpStatusCode _status;

            [Xunit.Fact]
            public void Test1()
            {
                Given("the server refuses the book");
                _status = HttpStatusCode.BadRequest;
                When("I lend it");
                _response.Dispose();
                {{thenSteps}}
            }

            {{helpers}}
        }
        """;
}
