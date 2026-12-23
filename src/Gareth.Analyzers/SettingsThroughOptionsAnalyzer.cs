using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SettingsThroughOptionsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0009";

    private const string ConfigurationTypeName = "Microsoft.Extensions.Configuration.IConfiguration";
    private const string ConfigurationSectionTypeName = "Microsoft.Extensions.Configuration.IConfigurationSection";
    private const string ConfigurationBinderTypeName = "Microsoft.Extensions.Configuration.ConfigurationBinder";
    private const string ConfigurationExtensionsTypeName = "Microsoft.Extensions.Configuration.ConfigurationExtensions";
    private const string ValuePropertyName = "Value";

    private static readonly string[] ConfigurationReadMethodNames = ["GetSection", "GetChildren"];
    private static readonly string[] ExtensionReadMethodNames = ["GetConnectionString", "GetRequiredSection", "AsEnumerable", "Exists"];

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Read settings through options classes",
        messageFormat: "Don't read settings with '{0}'. Bind the section to an options record and take IOptions<T>, so the setting is checked when the app starts.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Settings are bound to options records with AddOptions<T>().BindConfiguration(section) and " +
            "checked with ValidateOnStart, so a missing or wrong setting stops the app when it starts. Reading " +
            "IConfiguration by key, with its indexer, GetSection, GetValue, Get, Bind or GetConnectionString, " +
            "skips that check. Writing a setting, test projects and generated code are exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(StartCompilation);
    }

    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        if (TestMethods.IsTestFrameworkReferencedBy(context.Compilation)
            || context.Compilation.GetTypeByMetadataName(ConfigurationTypeName) is not { } configurationType)
        {
            return;
        }

        var types = new ConfigurationTypes(
            configurationType,
            context.Compilation.GetTypeByMetadataName(ConfigurationSectionTypeName),
            context.Compilation.GetTypeByMetadataName(ConfigurationBinderTypeName),
            context.Compilation.GetTypeByMetadataName(ConfigurationExtensionsTypeName));

        context.RegisterOperationAction(
            operationContext => AnalyzeMemberUse(operationContext, types),
            OperationKind.Invocation,
            OperationKind.PropertyReference,
            OperationKind.MethodReference);
    }

    private static void AnalyzeMemberUse(OperationAnalysisContext context, ConfigurationTypes types)
    {
        var member = context.Operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IMemberReferenceOperation reference => reference.Member,
            _ => null,
        };

        if (member is null
            || !IsRead(member, types)
            || IsWritten(context.Operation)
            || IsOnAReportedRead(context.Operation, types)
            || !GeneratedCode.IsWrittenByPeople(context.Operation.Syntax.GetLocation()))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            context.Operation.Syntax.GetLocation(),
            DisplayName(member)));
    }

    private static bool IsRead(ISymbol member, ConfigurationTypes types)
    {
        var containingType = member.ContainingType?.OriginalDefinition;
        if (containingType is null)
        {
            return false;
        }

        if (SymbolEqualityComparer.Default.Equals(containingType, types.Binder))
        {
            return true;
        }

        if (SymbolEqualityComparer.Default.Equals(containingType, types.Extensions))
        {
            return ExtensionReadMethodNames.Contains(member.Name);
        }

        if (!Implements(containingType, types.Configuration))
        {
            return false;
        }

        return member switch
        {
            IPropertySymbol { IsIndexer: true } => true,
            IPropertySymbol { Name: ValuePropertyName } => types.Section is not null && Implements(containingType, types.Section),
            IMethodSymbol method => ConfigurationReadMethodNames.Contains(method.Name),
            _ => false,
        };
    }

    private static bool IsOnAReportedRead(IOperation operation, ConfigurationTypes types)
    {
        var receiver = operation switch
        {
            IInvocationOperation { TargetMethod.IsExtensionMethod: true } invocation when invocation.Arguments.Length > 0 =>
                invocation.Arguments[0].Value,
            IInvocationOperation invocation => invocation.Instance,
            IMemberReferenceOperation reference => reference.Instance,
            _ => null,
        };

        while (receiver is IConversionOperation conversion)
        {
            receiver = conversion.Operand;
        }

        ISymbol? receiverMember = receiver switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IPropertyReferenceOperation reference => reference.Property,
            _ => null,
        };

        return receiverMember is not null && IsRead(receiverMember, types);
    }

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol @interface) =>
        SymbolEqualityComparer.Default.Equals(type, @interface)
        || type.AllInterfaces.Any(implemented => SymbolEqualityComparer.Default.Equals(implemented, @interface));

    private static bool IsWritten(IOperation operation) =>
        operation.Parent is IAssignmentOperation assignment && assignment.Target == operation;

    private static string DisplayName(ISymbol member) =>
        member is IPropertySymbol { IsIndexer: true } ? $"{member.ContainingType.Name}[...]" : member.Name;
}
