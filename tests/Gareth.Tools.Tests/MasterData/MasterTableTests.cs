using Gareth.Shared.MasterData;
using System.Text;
using System.Text.Json;
using Gareth.Tools.MasterData;

namespace Gareth.Tools.Tests.MasterData;

public class MasterTableTests
{
    private static readonly MasterTableLayout Layout = new("MasterThing",
    [
        new("Label", MasterColumnType.Text, 0),
        new("Id", MasterColumnType.LongNumber, 1),
        new("Rank", MasterColumnType.WholeNumber, 3),
        new("Scale", MasterColumnType.RealNumber, 4),
        new("IsHead", MasterColumnType.Flag, 5),
    ]);

    [Fact(DisplayName = "Master table should write each column by name and type when a row has every field")]
    public void Test1()
    {
        Given("a row with every field, and an unused slot between two of them");
        var data = SyntheticMasterTable.Create(6, new Dictionary<int, object>
        {
            [0] = "Mana の剣",
            [1] = 210010000101L,
            [3] = -7,
            [4] = 0.3f,
            [5] = true,
        });

        When("I write it as JSON");
        var (count, json) = Write(data);

        Then("I expect one row with the values under their column names");
        count.Should().Be(1);
        JsonElement.DeepEquals(json, JsonElement.Parse(
            """[{"Label":"Mana の剣","Id":210010000101,"Rank":-7,"Scale":0.3,"IsHead":true}]""")).Should().BeTrue(json.ToString());
    }

    [Theory(DisplayName = "Master table should write the default values when a row ")]
    [InlineData("leaves its fields out", 6)]
    [InlineData("comes from a table with fewer columns", 1)]
    public void Test2(string _, int slotCount)
    {
        Given("a row without fields");
        var data = SyntheticMasterTable.Create(slotCount, new Dictionary<int, object>());

        When("I write it as JSON");
        var (_, json) = Write(data);

        Then("I expect null text, zero numbers and a false flag");
        JsonElement.DeepEquals(json, JsonElement.Parse(
            """[{"Label":null,"Id":0,"Rank":0,"Scale":0,"IsHead":false}]""")).Should().BeTrue(json.ToString());
    }

    [Fact(DisplayName = "Master table should be refused by name when its data is cut short")]
    public void Test3()
    {
        Given("a table without its last bytes");
        var data = SyntheticMasterTable.Create(6, new Dictionary<int, object> { [0] = "a label" })[..^3];

        When("I write it as JSON");
        var act = () => Write(data);

        Then("I expect an error that names the table");
        act.Should().Throw<InvalidDataException>().WithMessage("MasterThing is damaged.");
    }

    [Fact(DisplayName = "Master table layouts should give every column of a table its own name and slot")]
    public void Test4()
    {
        When("I look at each table's columns");
        var layouts = MasterTableLayouts.Version1131;

        Then("I expect no name or slot twice in a table");
        layouts.Should().AllSatisfy(layout =>
        {
            layout.Columns.Select(column => column.Name).Should().OnlyHaveUniqueItems(layout.Name);
            layout.Columns.Select(column => column.Slot).Should().OnlyHaveUniqueItems(layout.Name);
        });
    }

    private static (int Count, JsonElement Json) Write(byte[] data)
    {
        using var output = new MemoryStream();
        var count = new MasterTable(data).WriteJson(Layout, output);
        return (count, JsonElement.Parse(Encoding.UTF8.GetString(output.ToArray())));
    }
}
