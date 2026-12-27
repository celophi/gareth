using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StoredTypeAttributesAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0022";

    private const string DatabaseTypeName = "MongoDB.Driver.IMongoDatabase";
    private const string GetCollectionMethodName = "GetCollection";
    private const string AttributesNamespace = "MongoDB.Bson.Serialization.Attributes.";
    private const string ElementAttributeName = AttributesNamespace + "BsonElementAttribute";
    private const string IdAttributeName = AttributesNamespace + "BsonIdAttribute";
    private const string IgnoreAttributeName = AttributesNamespace + "BsonIgnoreAttribute";
    private const string IgnoreExtraElementsAttributeName = AttributesNamespace + "BsonIgnoreExtraElementsAttribute";
    private const string ClassMapTypeName = "MongoDB.Bson.Serialization.BsonClassMap";
    private const string ConventionRegistryTypeName = "MongoDB.Bson.Serialization.Conventions.ConventionRegistry";

    private static readonly ImmutableHashSet<string> MappingMethodNames =
        ImmutableHashSet.Create("RegisterClassMap", "TryRegisterClassMap", "Register");

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Stored types are mapped with attributes",
        messageFormat: "'{0}' {1}. A type stored in MongoDB says how it's saved with attributes: {2}.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every type stored in MongoDB has [BsonIgnoreExtraElements], and each of its properties has " +
            "[BsonElement] with the saved name, [BsonId] or [BsonIgnore]. The saved name is then next to the property and " +
            "stays the same when the property is renamed, so documents saved earlier still load. Class maps and " +
            "conventions decide the same thing out of sight, so they aren't used.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(ClassMapTypeName) is null)
            {
                return;
            }

            var checkedTypes = new ConcurrentDictionary<ISymbol, bool>(SymbolEqualityComparer.Default);
            startContext.RegisterOperationAction(operationContext => AnalyzeInvocation(operationContext, checkedTypes), OperationKind.Invocation);
            startContext.RegisterOperationAction(AnalyzeCreation, OperationKind.ObjectCreation);
        });
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, ConcurrentDictionary<ISymbol, bool> checkedTypes)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (method is { Name: GetCollectionMethodName, TypeArguments.Length: 1 } && IsDatabase(method.ContainingType))
        {
            CheckStoredTypes(context, method.TypeArguments[0], checkedTypes);
        }
        else if (MappingMethodNames.Contains(method.Name)
            && method.ContainingType.ToDisplayString() is ClassMapTypeName or ConventionRegistryTypeName)
        {
            ReportMapping(context, $"{method.ContainingType.Name}.{method.Name}");
        }
    }

    private static void AnalyzeCreation(OperationAnalysisContext context)
    {
        for (var type = context.Operation.Type; type is not null; type = type.BaseType)
        {
            if (type.ToDisplayString() == ClassMapTypeName)
            {
                ReportMapping(context, context.Operation.Type!.Name);
                return;
            }
        }
    }

    private static void ReportMapping(OperationAnalysisContext context, string name) =>
        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            context.Operation.Syntax.GetLocation(),
            name,
            "maps stored types away from the types themselves",
            "move the mapping onto the type"));

    private static bool IsDatabase(INamedTypeSymbol type) =>
        type.ToDisplayString() == DatabaseTypeName
        || type.AllInterfaces.Any(candidate => candidate.ToDisplayString() == DatabaseTypeName);

    private static void CheckStoredTypes(
        OperationAnalysisContext context, ITypeSymbol collectionType, ConcurrentDictionary<ISymbol, bool> checkedTypes)
    {
        var waiting = new Stack<ITypeSymbol>();
        waiting.Push(collectionType);

        while (waiting.Count > 0)
        {
            switch (waiting.Pop())
            {
                case IArrayTypeSymbol array:
                    waiting.Push(array.ElementType);
                    break;

                case INamedTypeSymbol named:
                    foreach (var argument in named.TypeArguments)
                    {
                        waiting.Push(argument);
                    }

                    if (IsOurs(named) && checkedTypes.TryAdd(named.OriginalDefinition, true))
                    {
                        CheckType(context, named, waiting);
                    }

                    break;
            }
        }
    }

    private static bool IsOurs(INamedTypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Struct
        && type.Locations.Any(location => location.IsInSource);

    private static void CheckType(OperationAnalysisContext context, INamedTypeSymbol type, Stack<ITypeSymbol> waiting)
    {
        if (!IgnoresExtraElements(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                type.Locations[0],
                type.Name,
                "doesn't say what happens to saved fields it doesn't know",
                "add [BsonIgnoreExtraElements]"));
        }

        foreach (var member in type.GetMembers())
        {
            if (StoredTypeOf(member) is not { } storedType || HasAttribute(member, IgnoreAttributeName))
            {
                continue;
            }

            waiting.Push(storedType);

            if (!HasAttribute(member, IdAttributeName) && !HasSavedName(member))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    member.Locations[0],
                    $"{type.Name}.{member.Name}",
                    "doesn't say which name it's saved under",
                    $"add [BsonElement(\"{SavedNameFor(member.Name)}\")], or [BsonId] if it's the document's id"));
            }
        }
    }

    private static ITypeSymbol? StoredTypeOf(ISymbol member) =>
        member switch
        {
            { IsStatic: true } or { DeclaredAccessibility: not Accessibility.Public } => null,
            IPropertySymbol { IsIndexer: false } property when property.SetMethod is not null || IsAutoProperty(property) => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        };

    private static bool IsAutoProperty(IPropertySymbol property) =>
        property.ContainingType.GetMembers().OfType<IFieldSymbol>()
            .Any(field => SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property));

    private static bool IgnoresExtraElements(INamedTypeSymbol type) =>
        type.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == IgnoreExtraElementsAttributeName
            && !attribute.ConstructorArguments.Any(argument => argument.Value is false));

    private static bool HasSavedName(ISymbol member) =>
        member.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == ElementAttributeName
            && attribute.ConstructorArguments.Any(argument => argument.Value is string));

    private static bool HasAttribute(ISymbol member, string attributeName) =>
        member.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == attributeName);

    private static string SavedNameFor(string memberName) =>
        char.ToLowerInvariant(memberName[0]) + memberName.Substring(1);
}
