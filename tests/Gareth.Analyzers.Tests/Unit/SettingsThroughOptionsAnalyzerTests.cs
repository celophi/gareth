using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class SettingsThroughOptionsAnalyzerTests
{
    private const string ConfigurationSource = """
        using System.Collections.Generic;

        namespace Microsoft.Extensions.Configuration
        {
            public interface IConfiguration
            {
                string? this[string key] { get; set; }

                IConfigurationSection GetSection(string key);

                IEnumerable<IConfigurationSection> GetChildren();
            }

            public interface IConfigurationSection : IConfiguration
            {
                string Key { get; }

                string? Value { get; set; }
            }

            public interface IConfigurationBuilder
            {
                IConfigurationBuilder Add(object source);
            }

            public sealed class ConfigurationManager : IConfiguration, IConfigurationBuilder
            {
                public string? this[string key] { get => null; set { } }

                public IConfigurationSection GetSection(string key) => null!;

                public IEnumerable<IConfigurationSection> GetChildren() => [];

                public IConfigurationBuilder Add(object source) => this;
            }

            public static class ConfigurationBinder
            {
                public static T? GetValue<T>(this IConfiguration configuration, string key) => default;

                public static T? Get<T>(this IConfiguration configuration) => default;

                public static void Bind(this IConfiguration configuration, object instance) { }
            }

            public static class ConfigurationExtensions
            {
                public static string? GetConnectionString(this IConfiguration configuration, string name) => null;

                public static IConfigurationBuilder Add<TSource>(this IConfigurationBuilder builder, TSource source) => builder;
            }
        }
        """;

    private readonly SettingsThroughOptionsAnalyzer _analyzer = new();

    [Theory(DisplayName = "Settings through options analyzer should report reading a setting with ")]
    [InlineData("the indexer", "public string? Use(IConfiguration c) => c[\"Api:BaseUrl\"];", "c[\"Api:BaseUrl\"]", "IConfiguration[...]")]
    [InlineData("the indexer of a ConfigurationManager", "public string? Use(ConfigurationManager c) => c[\"Api:BaseUrl\"];", "c[\"Api:BaseUrl\"]", "ConfigurationManager[...]")]
    [InlineData("GetSection", "public object Use(IConfiguration c) => c.GetSection(\"Api\");", "c.GetSection(\"Api\")", "GetSection")]
    [InlineData("GetSection as a method group", "public Func<string, IConfigurationSection> Use(IConfiguration c) => c.GetSection;", "c.GetSection", "GetSection")]
    [InlineData("GetChildren", "public object Use(IConfiguration c) => c.GetChildren();", "c.GetChildren()", "GetChildren")]
    [InlineData("a section's Value", "public string? Use(IConfigurationSection s) => s.Value;", "s.Value", "Value")]
    [InlineData("GetValue", "public int Use(IConfiguration c) => c.GetValue<int>(\"Port\");", "c.GetValue<int>(\"Port\")", "GetValue")]
    [InlineData("Get", "public object? Use(IConfiguration c) => c.Get<string>();", "c.Get<string>()", "Get")]
    [InlineData("Bind", "public void Use(IConfiguration c, object o) => c.Bind(o);", "c.Bind(o)", "Bind")]
    [InlineData("GetConnectionString", "public string? Use(IConfiguration c) => c.GetConnectionString(\"Gareth\");", "c.GetConnectionString(\"Gareth\")", "GetConnectionString")]
    public async Task Test1(string _, string member, string expectedUse, string expectedName)
    {
        Given("a class in production code that reads a setting");
        var source = SourceWith(member);

        When("I analyze the source");
        var diagnostics = await GetDiagnosticsAsync(source);

        Then("I expect a single error for rule BSP0009 that names the read");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0009");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"Don't read settings with '{expectedName}'. Bind the section to an options record and take IOptions<T>, so the setting is checked when the app starts.");

        Then("I expect it to be at the read");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(expectedUse);
    }

    [Theory(DisplayName = "Settings through options analyzer should not report ")]
    [InlineData("writing a setting", "public void Use(IConfiguration c) => c[\"Api:BaseUrl\"] = \"http://localhost/\";")]
    [InlineData("adding a source", "public void Use(ConfigurationManager c) => c.Add(new object());")]
    [InlineData("adding a source with an extension", "public void Use(IConfigurationBuilder b) => b.Add<object>(new object());")]
    [InlineData("a section's key", "public string Use(IConfigurationSection s) => s.Key;")]
    public async Task Test2(string _, string member)
    {
        Given("a class in production code that uses configuration without reading a setting");
        var source = SourceWith(member);

        When("I analyze the source");
        var diagnostics = await GetDiagnosticsAsync(source);

        Then("I expect no errors");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Settings through options analyzer should report a chain of reads once, at the first read")]
    public async Task Test3()
    {
        Given("a method that reads a setting from a section it got by name");
        var source = SourceWith("public int Use(IConfiguration c) => c.GetSection(\"Api\").GetValue<int>(\"Port\") + c.GetSection(\"Api\")[\"Port\"]!.Length;");

        When("I analyze the source");
        var diagnostics = await GetDiagnosticsAsync(source);

        Then("I expect one error for each chain, at GetSection");
        diagnostics.Should().HaveCount(2);
        diagnostics.Select(diagnostic => diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan))
            .Should().AllBe("c.GetSection(\"Api\")");
    }

    [Fact(DisplayName = "Settings through options analyzer should not report reads in a test project")]
    public async Task Test4()
    {
        Given("a test project that reads a setting");
        var source = SourceWith("public string? Use(IConfiguration c) => c[\"Api:BaseUrl\"];");

        When("I analyze the source with the test frameworks referenced");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, externalSource: ConfigurationSource, externalAssemblyName: "Microsoft.Extensions.Configuration.Abstractions");

        Then("I expect no errors");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Settings through options analyzer should not report reads in generated code")]
    public async Task Test5()
    {
        Given("a generated file that reads a setting");
        var source = SourceWith("public string? Use(IConfiguration c) => c[\"Api:BaseUrl\"];");

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer,
            source,
            filePath: "Settings.g.cs",
            externalSource: ConfigurationSource,
            referenceTestFrameworks: false,
            externalAssemblyName: "Microsoft.Extensions.Configuration.Abstractions");

        Then("I expect no errors");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Settings through options analyzer should not report a type of our own named like the configuration")]
    public async Task Test6()
    {
        Given("a project without Microsoft's configuration, with an IConfiguration of its own");
        var source = """
            namespace Library;

            public interface IConfiguration
            {
                string? this[string key] { get; }
            }

            public class Shelf
            {
                public string? Use(IConfiguration c) => c["Api:BaseUrl"];
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect no errors");
        diagnostics.Should().BeEmpty();
    }

    private static string SourceWith(string member) => $$"""
        using System;
        using Microsoft.Extensions.Configuration;

        namespace Library;

        public class Settings
        {
            {{member}}
        }
        """;

    private Task<IReadOnlyList<Diagnostic>> GetDiagnosticsAsync(string source) =>
        AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer,
            source,
            externalSource: ConfigurationSource,
            referenceTestFrameworks: false,
            externalAssemblyName: "Microsoft.Extensions.Configuration.Abstractions");
}
