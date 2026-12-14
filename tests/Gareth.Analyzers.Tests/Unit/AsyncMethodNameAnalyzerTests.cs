using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class AsyncMethodNameAnalyzerTests
{
    private readonly AsyncMethodNameAnalyzer _analyzer = new();

    private const string ExternalLibrary = """
        using System;
        using System.Threading.Tasks;

        namespace External
        {
            public interface ISaver { Task Save(); }
            public abstract class Reader { public abstract Task Read(); }
        }

        namespace NUnit.Framework
        {
            public class TestAttribute : Attribute { }
        }

        namespace Microsoft.VisualStudio.TestTools.UnitTesting
        {
            public class TestMethodAttribute : Attribute { }
        }
        """;

    [Theory(DisplayName = "Async method name analyzer should report a method without the Async suffix when the method ")]
    [InlineData("is declared async", "async Task Load() => await Task.Yield();")]
    [InlineData("is declared async void", "async void Load() => await Task.Yield();")]
    [InlineData("returns Task", "Task Load() => Task.CompletedTask;")]
    [InlineData("returns Task<T>", "Task<int> Load() => Task.FromResult(1);")]
    [InlineData("returns ValueTask", "ValueTask Load() => ValueTask.CompletedTask;")]
    [InlineData("returns ValueTask<T>", "ValueTask<int> Load() => ValueTask.FromResult(1);")]
    [InlineData("returns IAsyncEnumerable<T>", "async IAsyncEnumerable<int> Load() { await Task.Yield(); yield return 1; }")]
    [InlineData("is static", "static Task Load() => Task.CompletedTask;")]
    [InlineData("is virtual", "public virtual Task Load() => Task.CompletedTask;")]
    public async Task Test1(string _, string method)
    {
        Given("a class with the method");
        var source = $$"""
            using System.Collections.Generic;
            using System.Threading.Tasks;

            public class Library
            {
                {{method}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect the method to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Method 'Load' is asynchronous, so its name must end with 'Async'. Rename it to 'LoadAsync'.");
    }

    [Fact(DisplayName = "Async method name analyzer should report an interface method without the Async suffix")]
    public async Task Test2()
    {
        Given("an interface with an async method without the Async suffix");
        var source = """
            using System.Threading.Tasks;

            public interface ILibrary
            {
                Task<int> CountBooks();
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect the interface method to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Method 'CountBooks' is asynchronous, so its name must end with 'Async'. Rename it to 'CountBooksAsync'.");
    }

    [Fact(DisplayName = "Async method name analyzer should report a local function without the Async suffix")]
    public async Task Test3()
    {
        Given("a method with an async local function without the Async suffix");
        var source = """
            using System.Threading.Tasks;

            public class Library
            {
                public async Task LoadAsync()
                {
                    await Fetch();

                    async Task Fetch() => await Task.Yield();
                }
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect the local function to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Method 'Fetch' is asynchronous, so its name must end with 'Async'. Rename it to 'FetchAsync'.");
    }

    [Fact(DisplayName = "Async method name analyzer should report an error at the method name with a link to the rule")]
    public async Task Test4()
    {
        Given("a class with an async method without the Async suffix");
        var source = """
            using System.Threading.Tasks;

            public class Library
            {
                public Task Load() => Task.CompletedTask;
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect a single error for rule BSP0001");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0001");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);

        Then("I expect it to be at the method name");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("Load");

        Then("I expect it to link to the rule's documentation");
        diagnostic.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/blazor-startup-project/blob/main/docs/analyzers/BSP0001.md");
    }

    [Theory(DisplayName = "Async method name analyzer should not report a method when the method ")]
    [InlineData("ends with Async", "public class Library { public async Task LoadAsync() => await Task.Yield(); }")]
    [InlineData("is synchronous", "public class Library { public int Load() => 1; }")]
    [InlineData("returns void", "public class Library { public void Load() { } }")]
    [InlineData("overrides a method", "public class Library : External.Reader { public override Task Read() => Task.CompletedTask; }")]
    [InlineData("implements an interface method", "public class Library : External.ISaver { public Task Save() => Task.CompletedTask; }")]
    [InlineData("explicitly implements an interface method", "public class Library : External.ISaver { Task External.ISaver.Save() => Task.CompletedTask; }")]
    [InlineData("is an xUnit fact", "public class Library { [Xunit.Fact] public async Task Load() => await Task.Yield(); }")]
    [InlineData("is an xUnit theory", "public class Library { [Xunit.Theory, Xunit.InlineData(1)] public async Task Load(int value) => await Task.Delay(value); }")]
    [InlineData("is an NUnit test", "public class Library { [NUnit.Framework.Test] public async Task Load() => await Task.Yield(); }")]
    [InlineData("is an MSTest test method", "public class Library { [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod] public async Task Load() => await Task.Yield(); }")]
    [InlineData("is the program's entry point", "public class Program { public static async Task Main() => await Task.Yield(); }")]
    [InlineData("is an async lambda", "public class Library { public void Load() { System.Func<Task> load = async () => await Task.Yield(); } }")]
    public async Task Test5(string _, string type)
    {
        Given("a type with the method");
        var source = $$"""
            using System.Threading.Tasks;

            {{type}}
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, externalSource: ExternalLibrary);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Async method name analyzer should not report a method in generated code when the generated file ")]
    [InlineData("starts with an auto-generated comment", "// <auto-generated/>", "Library.cs")]
    [InlineData("starts with an autogenerated comment", "// <autogenerated />", "Library.cs")]
    [InlineData("has a .g.cs extension", "", "Library.g.cs")]
    [InlineData("has a .designer.cs extension", "", "Library.designer.cs")]
    public async Task Test6(string _, string header, string filePath)
    {
        Given("generated code with an async method without the Async suffix");
        var source = $$"""
            {{header}}
            using System.Threading.Tasks;

            public class Library
            {
                public Task Load() => Task.CompletedTask;
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Async method name analyzer should report a method in a Razor @code block at its line in the .razor file")]
    public async Task Test7()
    {
        Given("code generated from a .razor file, whose @code block has an async method without the Async suffix");
        var source = """
            // <auto-generated/>
            using System.Threading.Tasks;

            public partial class Counter
            {
            #line 12 "Components/Pages/Counter.razor"
                private async Task IncrementCount() => await Task.Yield();
            #line default
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Counter_razor.g.cs");

        Then("I expect the method to be reported");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            "Method 'IncrementCount' is asynchronous, so its name must end with 'Async'. Rename it to 'IncrementCountAsync'.");

        Then("I expect it to be reported in the .razor file, on line 12");
        var mappedSpan = diagnostic.Location.GetMappedLineSpan();
        mappedSpan.Path.Should().Be("Components/Pages/Counter.razor");
        (mappedSpan.StartLinePosition.Line + 1).Should().Be(12);
    }

    [Fact(DisplayName = "Async method name analyzer should not report the program's entry point when it is top-level statements that await")]
    public async Task Test8()
    {
        Given("a program whose top-level statements await");
        var source = """
            using System.Threading.Tasks;

            await Task.Yield();
            return 0;
            """;

        When("I analyze the program");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Program.cs", outputKind: Microsoft.CodeAnalysis.OutputKind.ConsoleApplication);

        Then("I expect nothing to be reported, because the compiler names that method");
        diagnostics.Should().BeEmpty();
    }
}
