using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.PlayerFiles;
using Gareth.Infrastructure.Repositories.PlayerMapping;

namespace Gareth.Infrastructure.Tests.Providers.PlayerFiles;

public sealed class PlayerFileProviderTests
{
    private readonly PlayerDataModel _stored = StoredPlayers.WithEveryField();
    private readonly PlayerFileProvider _files = new();

    [Fact(DisplayName = "Player file provider should read back every field it wrote, except the player's number and version")]
    public void Test1()
    {
        Given("the file of a player with a value in every field");
        var json = _files.Write(PlayerDataMapping.PlayerOf(_stored));

        When("I read it for player number 9");
        var player = _files.Read(AccountNumber.From(9), json);

        Then("I expect the same player under that number, never saved before");
        PlayerDataMapping.DataOf(player).Should().BeEquivalentTo(_stored with { Number = 9, Version = 0 }, options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Player file provider should name the fields as the database does, and write plain numbers")]
    public void Test2()
    {
        When("I write a player's file");
        var file = JsonNode.Parse(_files.Write(PlayerDataMapping.PlayerOf(_stored)))!.AsObject();

        Then("I expect the database's names and plain numbers");
        file["characters"]![0]!["masterCharacterId"]!.ToJsonString().Should().Be("600210305001");
        file["items"]![0]!.ToJsonString().Should().Be("""{"masterId":1050001,"quantity":4}""");

        Then("I expect neither the number nor the version, which belong to its server");
        file.Select(field => field.Key).Should().NotContain(["_id", "number", "version"]);
    }

    [Fact(DisplayName = "Player file provider should still read a file written before the names came from the database")]
    public void Test3()
    {
        Given("a file as Gareth first wrote them, with a number and version of zero and with empty fields");
        var json = JsonSerializer.Serialize(
            _stored with { Number = 0, Version = 0, QuestBattle = null, LastPaidQuestDrops = null, HelperUses = [] }, JsonSerializerOptions.Web);

        When("I read it");
        var player = _files.Read(AccountNumber.From(9), json);

        Then("I expect the same player");
        PlayerDataMapping.DataOf(player).Should().BeEquivalentTo(
            _stored with { Number = 9, Version = 0, QuestBattle = null, LastPaidQuestDrops = null, HelperUses = [] },
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Player file provider should read a file from an older Gareth that lacks a newer field")]
    public void Test4()
    {
        Given("a file without weapon levels");
        var file = File();
        file.Remove("weaponLevels");

        When("I read it");
        var player = _files.Read(AccountNumber.From(9), file.ToJsonString());

        Then("I expect no weapon levels and the rest as it was");
        var data = PlayerDataMapping.DataOf(player);
        data.WeaponLevels.Should().BeEmpty();
        data.Gems.Should().Be(_stored.Gems);
    }

    [Theory(DisplayName = "Player file provider should refuse a file with ")]
    [InlineData("a field this Gareth doesn't know", "wings", "2", "*field wings.")]
    [InlineData("an unknown field inside an entry", "items", """[{"masterId":1050001,"quantity":4,"colour":"red"}]""", "*field items[0].colour.")]
    [InlineData("an id for the database", "_id", "12", "*field _id.")]
    [InlineData("an empty entry in a list", "characters", "[null]", "*field characters.")]
    [InlineData("nothing where a list belongs", "characters", "null", "*field characters.")]
    [InlineData("text where a number belongs", "gems", "\"many\"", "*damaged*")]
    [InlineData("a number with decimals", "gems", "1.5", "*damaged*")]
    [InlineData("a number too large to hold", "gems", "9000000000000", "*damaged*")]
    [InlineData("a date that doesn't exist", "registeredAt", "900000000000000000", "*damaged*")]
    [InlineData("the same item twice", "items", """[{"masterId":1,"quantity":4},{"masterId":1,"quantity":5}]""", "*damaged*")]
    public void Test5(string _, string field, string value, string details)
    {
        Given("a player's file with that change");
        var file = File();
        file[field] = JsonNode.Parse(value);

        When("I read it");
        var read = () => _files.Read(AccountNumber.From(9), file.ToJsonString());

        Then("I expect the refusal to say what is wrong");
        ShouldBeRefused(read, details);
    }

    [Theory(DisplayName = "Player file provider should refuse a file that is ")]
    [InlineData("not JSON", "not json")]
    [InlineData("a list", "[]")]
    [InlineData("naming a field twice", """{"gems":1,"gems":2}""")]
    public void Test6(string _, string json)
    {
        When("I read it");
        var read = () => _files.Read(AccountNumber.From(9), json);

        Then("I expect the refusal");
        ShouldBeRefused(read, "*damaged*");
    }

    private JsonObject File() => JsonNode.Parse(_files.Write(PlayerDataMapping.PlayerOf(_stored)))!.AsObject();

    private static void ShouldBeRefused(Func<Player> read, string details)
    {
        var refusal = read.Should().Throw<GameException>().Which;
        refusal.ErrorType.Should().Be(GameErrorType.AccountTransferInvalid);
        refusal.Details.Should().Match(details);
    }
}
