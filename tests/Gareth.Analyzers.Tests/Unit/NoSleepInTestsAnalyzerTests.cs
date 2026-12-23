using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class NoSleepInTestsAnalyzerTests
{
    private readonly NoSleepInTestsAnalyzer _analyzer = new();

    [Theory(DisplayName = "No sleep in tests analyzer should report a test that waits a set time with ")]
    [InlineData("Task.Delay", "await System.Threading.Tasks.Task.Delay(50);", "Task.Delay")]
    [InlineData("Task.Delay and a token", "await System.Threading.Tasks.Task.Delay(System.TimeSpan.FromSeconds(1), System.Threading.CancellationToken.None);", "Task.Delay")]
    [InlineData("an endless Task.Delay", "await System.Threading.Tasks.Task.Delay(System.Threading.Timeout.Infinite);", "Task.Delay")]
    [InlineData("Thread.Sleep", "System.Threading.Thread.Sleep(50);", "Thread.Sleep")]
    public async Task Test1(string _, string statement, string sleep)
    {
        Given("a test with that statement");
        var source = Specification(statement);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect the test reported with how it waits");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            $"'Test1' waits a set time with '{sleep}'. Wait for a signal instead, such as a TaskCompletionSource the code " +
            "completes, with a long deadline only so a bug fails the test instead of hanging it.");
    }

    [Theory(DisplayName = "No sleep in tests analyzer should not report a test that waits for ")]
    [InlineData("a signal", "var done = new System.Threading.Tasks.TaskCompletionSource(); done.SetResult(); await done.Task;")]
    [InlineData("a signal with a deadline", "var done = new System.Threading.Tasks.TaskCompletionSource(); done.SetResult(); await done.Task.WaitAsync(System.TimeSpan.FromSeconds(10));")]
    [InlineData("a task that is already done", "await System.Threading.Tasks.Task.CompletedTask;")]
    public async Task Test2(string _, string statement)
    {
        Given("a test with that statement");
        var source = Specification(statement);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "No sleep in tests analyzer should report an error at the call that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("a test that sleeps for 50 milliseconds");
        var source = Specification("System.Threading.Thread.Sleep(50);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect a single error for rule BSP0020 at the call, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0020");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("System.Threading.Thread.Sleep(50)");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0020");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Theory(DisplayName = "No sleep in tests analyzer should not report a sleep in ")]
    [InlineData("generated code", "BookSpecification.g.cs", true)]
    [InlineData("a project with no test framework", "Library.cs", false)]
    public async Task Test4(string _, string filePath, bool referenceTestFrameworks)
    {
        Given("a method that sleeps for 50 milliseconds");
        var source = Specification("System.Threading.Thread.Sleep(50);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath, referenceTestFrameworks: referenceTestFrameworks);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "No sleep in tests analyzer should not report a method of our own named Delay")]
    public async Task Test5()
    {
        Given("a test that calls a Delay method on a class of our own");
        const string source = """
            public static class Clock
            {
                public static System.Threading.Tasks.Task Delay(int milliseconds) => System.Threading.Tasks.Task.CompletedTask;
            }

            public class BookSpecification
            {
                public async System.Threading.Tasks.Task Test1()
                {
                    await Clock.Delay(50);
                }
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string Specification(string statement) => $$"""
        public class BookSpecification
        {
            public async System.Threading.Tasks.Task Test1()
            {
                {{statement}}
            }
        }
        """;
}
