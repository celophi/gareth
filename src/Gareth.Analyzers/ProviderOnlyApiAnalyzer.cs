using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ProviderOnlyApiAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0006";

    private const string ProvidersNamespaceName = "Providers";
    private const string GuidCreateVersion7MethodName = "CreateVersion7";
    private const string RandomTypeName = "System.Random";
    private const string FileTypeName = "System.IO.File";
    private const string DirectoryTypeName = "System.IO.Directory";

    private const string TimeProvider = "a TimeProvider";
    private const string TheClock = "the clock";
    private const string GuidProvider = "an IGuidProvider";
    private const string NewIds = "new ids";
    private const string RandomProvider = "an IRandomProvider";
    private const string DrawsAndRolls = "draws and rolls";
    private const string FileProvider = "a provider that reaches the files";
    private const string WhatIsOnDisk = "what is on disk";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Use a provider for the clock, randomness, new GUIDs and files",
        messageFormat: "Don't use {0} outside a provider. Take {1}, so tests can control {2}.",
        category: "Testability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Production code reaches the current time, random numbers, new GUIDs and the file system only " +
            "through providers, so tests can control them. Code in a Providers namespace, test projects and " +
            "generated code are exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    private static readonly ProviderOnlyMember[] Members =
    [
        new(typeof(DateTime).FullName, nameof(DateTime.Now), TimeProvider, TheClock),
        new(typeof(DateTime).FullName, nameof(DateTime.UtcNow), TimeProvider, TheClock),
        new(typeof(DateTime).FullName, nameof(DateTime.Today), TimeProvider, TheClock),
        new(typeof(DateTimeOffset).FullName, nameof(DateTimeOffset.Now), TimeProvider, TheClock),
        new(typeof(DateTimeOffset).FullName, nameof(DateTimeOffset.UtcNow), TimeProvider, TheClock),
        new(typeof(Guid).FullName, nameof(Guid.NewGuid), GuidProvider, NewIds),
        new(typeof(Guid).FullName, GuidCreateVersion7MethodName, GuidProvider, NewIds),
        new(RandomTypeName, memberName: null, RandomProvider, DrawsAndRolls),
        new(FileTypeName, memberName: null, FileProvider, WhatIsOnDisk),
        new(DirectoryTypeName, memberName: null, FileProvider, WhatIsOnDisk),
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(StartCompilation);
    }

    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        if (TestMethods.IsTestFrameworkReferencedBy(context.Compilation))
        {
            return;
        }

        var membersByType = new Dictionary<INamedTypeSymbol, List<ProviderOnlyMember>>(SymbolEqualityComparer.Default);
        foreach (var member in Members)
        {
            if (context.Compilation.GetTypeByMetadataName(member.TypeMetadataName) is not { } type)
            {
                continue;
            }

            if (!membersByType.TryGetValue(type, out var members))
            {
                membersByType[type] = members = [];
            }

            members.Add(member);
        }

        context.RegisterOperationAction(
            operationContext => AnalyzeMemberUse(operationContext, membersByType),
            OperationKind.Invocation,
            OperationKind.PropertyReference,
            OperationKind.FieldReference,
            OperationKind.MethodReference,
            OperationKind.ObjectCreation);
    }

    private static void AnalyzeMemberUse(
        OperationAnalysisContext context,
        Dictionary<INamedTypeSymbol, List<ProviderOnlyMember>> membersByType)
    {
        var member = context.Operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IMemberReferenceOperation reference => reference.Member,
            IObjectCreationOperation creation => creation.Constructor,
            _ => null,
        };

        if (member?.ContainingType is not { } containingType
            || !membersByType.TryGetValue(containingType.OriginalDefinition, out var candidates)
            || candidates.FirstOrDefault(candidate => candidate.Matches(member)) is not { } providerOnlyMember
            || IsOnAReportedReceiver(context.Operation, containingType)
            || IsInProvider(context.ContainingSymbol)
            || !GeneratedCode.IsWrittenByPeople(context.Operation.Syntax.GetLocation()))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            context.Operation.Syntax.GetLocation(),
            ProviderOnlyMember.DisplayName(member),
            providerOnlyMember.Provider,
            providerOnlyMember.Controlled));
    }

    private static bool IsOnAReportedReceiver(IOperation operation, INamedTypeSymbol containingType)
    {
        var receiver = operation switch
        {
            IInvocationOperation invocation => invocation.Instance,
            IMemberReferenceOperation reference => reference.Instance,
            _ => null,
        };

        while (receiver is IConversionOperation conversion)
        {
            receiver = conversion.Operand;
        }

        var receiverMember = receiver switch
        {
            IInvocationOperation invocation => invocation.TargetMethod,
            IMemberReferenceOperation reference => reference.Member,
            IObjectCreationOperation creation => creation.Constructor,
            _ => null,
        };

        return SymbolEqualityComparer.Default.Equals(receiverMember?.ContainingType?.OriginalDefinition, containingType.OriginalDefinition);
    }

    private static bool IsInProvider(ISymbol symbol)
    {
        for (var ns = symbol.ContainingNamespace; ns is { IsGlobalNamespace: false }; ns = ns.ContainingNamespace)
        {
            if (ns.Name == ProvidersNamespaceName)
            {
                return true;
            }
        }

        return false;
    }
}
