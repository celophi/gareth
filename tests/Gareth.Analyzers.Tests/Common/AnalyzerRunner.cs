using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers.Tests.Common;

public static class AnalyzerRunner
{
    private static readonly MetadataReference[] FrameworkReferences =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

    private static readonly MetadataReference[] FrameworkReferencesWithoutTestFrameworks =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => !Path.GetFileName(path).StartsWith("Gareth.", StringComparison.Ordinal))
            .Where(path => !Path.GetFileName(path).StartsWith("xunit", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

    public static async Task<IReadOnlyList<Diagnostic>> GetDiagnosticsAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        string filePath = "Library.cs",
        string? externalSource = null,
        OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary,
        IEnumerable<AdditionalText>? additionalFiles = null,
        bool referenceTestFrameworks = true,
        string externalAssemblyName = "External",
        IReadOnlyDictionary<string, string>? globalOptions = null,
        IReadOnlyList<(string AssemblyName, string Source)>? externalAssemblies = null,
        string assemblyName = "Library")
    {
        var frameworkReferences = referenceTestFrameworks ? FrameworkReferences : FrameworkReferencesWithoutTestFrameworks;
        (string AssemblyName, string Source)[] assemblies = externalSource is null
            ? [.. externalAssemblies ?? []]
            : [(externalAssemblyName, externalSource), .. externalAssemblies ?? []];
        var references = assemblies.Aggregate(
            frameworkReferences,
            (built, assembly) => [.. built, Compile(assembly.AssemblyName, assembly.Source, $"{assembly.AssemblyName}.cs", built, OutputKind.DynamicallyLinkedLibrary).ToMetadataReference()]);

        var compilation = Compile(assemblyName, source, filePath, references, outputKind);

        return await compilation
            .WithAnalyzers([analyzer], new AnalyzerOptions(
                [.. additionalFiles ?? []],
                new InMemoryAnalyzerConfigOptionsProvider(globalOptions ?? new Dictionary<string, string>())))
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }

    private static CSharpCompilation Compile(
        string assemblyName, string source, string filePath, MetadataReference[] references, OutputKind outputKind)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.Latest),
            path: filePath,
            cancellationToken: TestContext.Current.CancellationToken);

        var compilation = CSharpCompilation.Create(
            assemblyName,
            [syntaxTree],
            references,
            new CSharpCompilationOptions(outputKind, nullableContextOptions: NullableContextOptions.Enable));

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty("the test source should compile");

        return compilation;
    }
}
