using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class GivenWhenThenAnalyzerTests
{
    private readonly GivenWhenThenAnalyzer _analyzer = new();

    [Theory(DisplayName = "Given when then analyzer should report the test when ")]
    [InlineData("it doesn't start with a step",
        """[Xunit.Fact] public void Test() { _count = 1; When("I add one"); _count++; Then("I expect two"); Check(); }""",
        new[] { "Test 'Test' must start with a Given or When step." })]
    [InlineData("it has no When step",
        """[Xunit.Fact] public void Test() { Given("the count is one"); _count = 1; Then("I expect one"); Check(); }""",
        new[] { "Then steps must come after the When step.", "Test 'Test' must have a When step." })]
    [InlineData("it has two When steps",
        """[Xunit.Fact] public void Test() { When("I add one"); _count++; When("I add another"); _count++; Then("I expect two"); Check(); }""",
        new[] { "A test can have only one When step. Split the test, or make the earlier steps Given steps." })]
    [InlineData("a Given step comes after the When step",
        """[Xunit.Fact] public void Test() { When("I add one"); _count++; Given("the count is one"); _count = 1; Then("I expect two"); Check(); }""",
        new[] { "Given steps must come before the When step." })]
    [InlineData("a Then step comes before the When step",
        """[Xunit.Fact] public void Test() { Then("I expect zero"); Check(); When("I add one"); _count++; Then("I expect one"); Check(); }""",
        new[] { "Then steps must come after the When step." })]
    [InlineData("its only Then step comes before the When step",
        """[Xunit.Fact] public void Test() { Then("I expect zero"); Check(); When("I add one"); _count++; }""",
        new[] { "Then steps must come after the When step.", "Test 'Test' must have at least one Then step after its When step." })]
    [InlineData("it has no Then step",
        """[Xunit.Fact] public void Test() { Given("the count is one"); _count = 1; When("I add one"); _count++; }""",
        new[] { "Test 'Test' must have at least one Then step after its When step." })]
    [InlineData("a step has no code after it",
        """[Xunit.Fact] public void Test() { Given("the count is one"); When("I add one"); _count++; Then("I expect two"); Check(); }""",
        new[] { "The Given step must be followed by the code that carries it out." })]
    [InlineData("the last step has no code after it",
        """[Xunit.Fact] public void Test() { When("I add one"); _count++; Then("I expect one"); }""",
        new[] { "The Then step must be followed by the code that carries it out." })]
    [InlineData("it has an expression body",
        """[Xunit.Fact] public void Test() => Check();""",
        new[] { "Test 'Test' must have a block body made of Given, When and Then steps." })]
    [InlineData("a step is inside a block",
        """[Xunit.Fact] public void Test() { When("I add one"); _count++; if (_count > 0) { Then("I expect one"); Check(); } Then("I expect it to be positive"); Check(); }""",
        new[] { "The Then step must be a statement directly in a test method's body, not in a helper, block, lambda or local function." })]
    [InlineData("a step is inside a lambda",
        """[Xunit.Fact] public void Test() { When("I add one"); System.Action add = () => { Given("the count is one"); _count++; }; add(); Then("I expect one"); Check(); }""",
        new[] { "The Given step must be a statement directly in a test method's body, not in a helper, block, lambda or local function." })]
    [InlineData("a step is inside a local function",
        """[Xunit.Fact] public void Test() { When("I add one"); Add(); Then("I expect one"); Check(); void Add() { Given("the count is zero"); _count++; } }""",
        new[] { "The Given step must be a statement directly in a test method's body, not in a helper, block, lambda or local function." })]
    [InlineData("a step is in a helper method",
        """[Xunit.Fact] public void Test() { When("I add one"); Add(); Then("I expect one"); Check(); } private void Add() { Given("the count is zero"); _count++; }""",
        new[] { "The Given step must be a statement directly in a test method's body, not in a helper, block, lambda or local function." })]
    [InlineData("a step's description is empty",
        """[Xunit.Fact] public void Test() { When(" "); _count++; Then("I expect one"); Check(); }""",
        new[] { "The When step must have a description that is a constant, non-empty string." })]
    [InlineData("a step's description isn't constant",
        """[Xunit.Fact] public void Test() { When($"I add {_count}"); _count++; Then("I expect one"); Check(); }""",
        new[] { "The When step must have a description that is a constant, non-empty string." })]
    public async Task Test1(string _, string members, string[] expectedMessages)
    {
        Given("a test class with the members");
        var source = $$"""
            using static Gareth.Testing.Steps;

            public class CounterTests
            {
                private int _count;

                private void Check() => System.Diagnostics.Debug.Assert(_count >= 0);

                {{members}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "CounterTests.cs");

        Then("I expect the test to be reported with the messages");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().BeEquivalentTo(expectedMessages);
    }

    [Fact(DisplayName = "Given when then analyzer should report an error at the step that is out of order with a link to the rule")]
    public async Task Test2()
    {
        Given("a test with a Given step after its When step");
        var source = """
            using static Gareth.Testing.Steps;

            public class CounterTests
            {
                private int _count;

                [Xunit.Fact]
                public void Test()
                {
                    When("I add one");
                    _count++;

                    Given("the count is one");
                    _count = 1;

                    Then("I expect two");
                    System.Diagnostics.Debug.Assert(_count == 2);
                }
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "CounterTests.cs");

        Then("I expect a single error for rule BSP0004");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0004");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);

        Then("I expect it to be at the Given step");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("""Given("the count is one");""");

        Then("I expect it to link to the rule's documentation");
        diagnostic.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/blazor-startup-project/blob/main/docs/analyzers/BSP0004.md");
    }

    [Theory(DisplayName = "Given when then analyzer should not report ")]
    [InlineData("a test with a When step and a Then step",
        """[Xunit.Fact] public void Test() { When("I add one"); _count++; Then("I expect one"); Check(); }""")]
    [InlineData("a test with several Given steps and several Then steps",
        """[Xunit.Fact] public void Test() { Given("the count is one"); _count = 1; Given("the count is doubled"); _count *= 2; When("I add one"); _count++; Then("I expect three"); Check(); Then("I expect it to be odd"); Check(); }""")]
    [InlineData("a theory written as steps",
        """[Xunit.Theory, Xunit.InlineData(1)] public void Test(int amount) { When("I add the amount"); _count += amount; Then("I expect the amount"); Check(); }""")]
    [InlineData("an async test written as steps",
        """[Xunit.Fact] public async System.Threading.Tasks.Task Test() { When("I wait and add one"); await System.Threading.Tasks.Task.Yield(); _count++; Then("I expect one"); Check(); }""")]
    [InlineData("a test with several statements and comments in each step",
        """[Xunit.Fact] public void Test() { When("I add two"); /* one at a time */ _count++; _count++; Then("I expect two"); Check(); Check(); }""")]
    [InlineData("a method that isn't a test",
        """public void Reset() { _count = 0; }""")]
    public async Task Test3(string _, string members)
    {
        Given("a test class with the members");
        var source = $$"""
            using static Gareth.Testing.Steps;

            public class CounterTests
            {
                private int _count;

                private void Check() => System.Diagnostics.Debug.Assert(_count >= 0);

                {{members}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "CounterTests.cs");

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }
}
