using System.Text;
using Gareth.Tools.Catalogs;

namespace Gareth.Tools.Tests.Catalogs;

public class AssetCatalogTests
{
    [Fact(DisplayName = "Asset catalog should give each bundle's download path, hash and cache name, and leave other assets out")]
    public void Test1()
    {
        Given("a catalog with one asset and two bundles");
        var catalog = SyntheticCatalog.Create(("aa11", "one.bundle", "cached-one.bundle"), ("bb22", "two.bundle", "cached-two.bundle"));

        When("I read its bundles");
        var bundles = AssetCatalog.ReadBundles(catalog);

        Then("I expect only the two bundles");
        bundles.Should().Equal(
            new CatalogBundle("aa11/one.bundle", "aa11", "cached-one.bundle"),
            new CatalogBundle("bb22/two.bundle", "bb22", "cached-two.bundle"));
    }

    [Theory(DisplayName = "Asset catalog should be refused as damaged when it ")]
    [InlineData("is not JSON", "not json")]
    [InlineData("has no bundle list", "{}")]
    [InlineData("has data that is not Base64", """{"m_InternalIds":[],"m_ProviderIds":[],"m_ExtraDataString":"","m_EntryDataString":"?"}""")]
    [InlineData("has an empty entry table", """{"m_InternalIds":[],"m_ProviderIds":[],"m_ExtraDataString":"","m_EntryDataString":""}""")]
    public void Test2(string _, string catalog)
    {
        Given("a damaged catalog");
        var data = Encoding.UTF8.GetBytes(catalog);

        When("I read its bundles");
        var act = () => AssetCatalog.ReadBundles(data);

        Then("I expect it to be refused");
        act.Should().Throw<InvalidDataException>().WithMessage("The asset catalog is damaged.");
    }

    [Fact(DisplayName = "Asset catalog should be refused when a bundle's options are not JSON")]
    public void Test3()
    {
        Given("a catalog whose bundle options are marked as text");
        var catalog = SyntheticCatalog.Create(optionsType: 1, ("aa11", "one.bundle", "cached-one.bundle"));

        When("I read its bundles");
        var act = () => AssetCatalog.ReadBundles(catalog);

        Then("I expect an error that gives the type");
        act.Should().Throw<InvalidDataException>().WithMessage("The asset catalog has options of type 1, which is not supported.");
    }

    [Fact(DisplayName = "Asset catalog password should be the catalog hash backwards")]
    public void Test4()
    {
        When("I make the password for a hash");
        var password = AssetCatalog.PasswordFor("8b15e1");

        Then("I expect the hash backwards");
        Encoding.UTF8.GetString(password).Should().Be("1e51b8");
    }
}
