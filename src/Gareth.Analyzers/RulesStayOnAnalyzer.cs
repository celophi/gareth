using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RulesStayOnAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0018";

    private const string RulePrefix = "BSP";
    private const string BuildOutputFolder = "obj";
    private const string ProjectDirectoryOption = "build_property.ProjectDir";
    private const string CheckIdParameterName = "checkId";

    private static readonly string[] SuppressionAttributeNames =
    [
        "System.Diagnostics.CodeAnalysis.SuppressMessageAttribute",
        "System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessageAttribute",
    ];

    private const string GeneratedCodeAttributeName = "System.CodeDom.Compiler.GeneratedCodeAttribute";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Our rules can't be switched off",
        messageFormat: "{0}",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Nothing switches off a BSP rule: not [SuppressMessage], #pragma, project settings or " +
            ".editorconfig, and not making code people write look generated, which most rules skip. Change the code " +
            "so it follows the rule instead.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
        context.RegisterSyntaxTreeAction(AnalyzeFile);
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
    {
        var attribute = (AttributeSyntax)context.Node;
        var location = attribute.GetLocation();
        if (!GeneratedCode.IsWrittenByPeople(location)
            || context.SemanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol?.ContainingType is not { } attributeType)
        {
            return;
        }

        var attributeName = attributeType.ToDisplayString();
        if (attributeName == GeneratedCodeAttributeName)
        {
            Report(context.ReportDiagnostic, location,
                "Don't mark code people write with [GeneratedCode]: most of our rules skip generated code. Remove the attribute.");
            return;
        }

        if (SuppressionAttributeNames.Contains(attributeName)
            && CheckIdOf(attribute) is { } checkIdArgument
            && context.SemanticModel.GetConstantValue(checkIdArgument.Expression, context.CancellationToken) is { HasValue: true, Value: string checkId }
            && RuleIdOf(checkId) is { } ruleId)
        {
            Report(context.ReportDiagnostic, location,
                $"Don't switch off {ruleId} with [{attributeType.Name.Replace("Attribute", string.Empty)}]. Our rules can't be suppressed: change the code so it follows the rule.");
        }
    }

    private static AttributeArgumentSyntax? CheckIdOf(AttributeSyntax attribute)
    {
        if (attribute.ArgumentList is not { } argumentList)
        {
            return null;
        }

        return argumentList.Arguments.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.Text == CheckIdParameterName)
            ?? argumentList.Arguments.Where(argument => argument.NameEquals is null && argument.NameColon is null).ElementAtOrDefault(1);
    }

    private static void AnalyzeFile(SyntaxTreeAnalysisContext context)
    {
        var tree = context.Tree;

        context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(ProjectDirectoryOption, out var projectDirectory);
        if (GeneratedCode.IsGenerated(tree) && IsWrittenByPeople(tree.FilePath, projectDirectory))
        {
            Report(context.ReportDiagnostic, Location.Create(tree, new TextSpan(0, 0)),
                $"'{Path.GetFileName(tree.FilePath)}' looks generated, so most of our rules skip it, but it is written by people. Rename it, or remove its auto-generated header.");
            return;
        }

        var pragmas = tree.GetRoot(context.CancellationToken)
            .DescendantNodes(descendIntoTrivia: true)
            .OfType<PragmaWarningDirectiveTriviaSyntax>()
            .Where(pragma => pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword));

        foreach (var pragma in pragmas)
        {
            var location = pragma.GetLocation();
            if (!GeneratedCode.IsWrittenByPeople(location))
            {
                continue;
            }

            foreach (var ruleId in pragma.ErrorCodes.Select(code => RuleIdOf(code.ToString())).OfType<string>())
            {
                Report(context.ReportDiagnostic, location,
                    $"Don't switch off {ruleId} with #pragma. Our rules can't be suppressed: change the code so it follows the rule.");
            }
        }
    }

    private static string? RuleIdOf(string checkId)
    {
        var id = checkId.Split(':')[0].Trim();
        return id.StartsWith(RulePrefix, StringComparison.OrdinalIgnoreCase) ? id.ToUpperInvariant() : null;
    }

    private static bool IsWrittenByPeople(string path, string? projectDirectory)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(projectDirectory))
        {
            if (!path.StartsWith(projectDirectory, StringComparison.Ordinal))
            {
                return false;
            }

            path = path.Substring(projectDirectory!.Length);
        }

        return !path.Split('/', '\\').Contains(BuildOutputFolder, StringComparer.OrdinalIgnoreCase);
    }

    private static void Report(Action<Diagnostic> report, Location location, string message) =>
        report(Diagnostic.Create(Rule, location, message));
}
