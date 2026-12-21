using System.Runtime.CompilerServices;
using Gareth.Api.Ggl;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Unit.Protocol;

public sealed class WireFormatTests
{
    private const string SnapshotName = "WireFormat.txt";
    private const string UpdateVariable = "GARETH_UPDATE_SNAPSHOTS";

    [Fact(DisplayName = "Wire format should keep every field name and type that the game sends or reads, unless the snapshot is updated on purpose")]
    public void Test1()
    {
        Given("every view model the game or its store talks to the server with");
        var viewModels = typeof(GameJson).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("ViewModel", StringComparison.Ordinal) && type.Namespace is not null)
            .Where(type => !type.Namespace!.EndsWith(".Admin", StringComparison.Ordinal))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        When("I list the JSON name and type of each of their fields");
        var actual = string.Join('\n', viewModels.SelectMany(FieldsOf)) + '\n';

        Then("I expect the list in the snapshot, which a change to the game protocol must update on purpose");
        var snapshot = SnapshotPath();
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(snapshot, actual);
        }

        actual.Should().Be(
            File.ReadAllText(snapshot),
            "a renamed or retyped field breaks the game; if the change is meant, run the tests with {0}=1 and review the snapshot's diff",
            UpdateVariable);
    }

    private static IEnumerable<string> FieldsOf(Type type)
    {
        var options = type.Namespace!.EndsWith(".Ggl", StringComparison.Ordinal) ? GglJson.Options : GameJson.Options;
        var info = options.GetTypeInfo(type);

        return info.Properties
            .OrderBy(property => property.Name, StringComparer.Ordinal)
            .Select(property => $"{type.Name}.{property.Name}: {NameOf(property.PropertyType)}");
    }

    private static string NameOf(Type type) => type switch
    {
        _ when Nullable.GetUnderlyingType(type) is { } underlying => $"{NameOf(underlying)}?",
        { IsArray: true } => $"{NameOf(type.GetElementType()!)}[]",
        { IsGenericType: true } => $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", type.GetGenericArguments().Select(NameOf))}>",
        _ => type.Name,
    };

    private static string SnapshotPath([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, SnapshotName);
}
