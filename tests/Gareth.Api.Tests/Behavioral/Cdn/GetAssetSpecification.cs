using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using static Gareth.Api.Tests.Common.CdnWebApplicationFactoryFixture;

namespace Gareth.Api.Tests.Behavioral.Cdn;

public class GetAssetSpecification : IClassFixture<CdnWebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;
    private readonly TestServer _server;

    public GetAssetSpecification(CdnWebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
        _server = webApplicationFactory.Server;
    }

    [Theory(DisplayName = "Get asset should serve the file from the CDN directory when it is ")]
    [InlineData("a catalog", $"Android/{CatalogHash}/catalog.json", "catalog")]
    [InlineData("a shared bundle", $"Android/{CatalogHash}/{SharedBundle}", "shared bundle")]
    [InlineData("a bundle in a language folder", $"Android/{CatalogHash}/en/{EnglishBundle}", "english bundle")]
    [InlineData("outside the Android folder", "notices.txt", "notices")]
    public async Task Test1(string _, string relativePath, string expectedContent)
    {
        When("I get the asset");
        var response = await GetAssetAsync(relativePath);

        Then("I expect the file as an octet stream");
        await ShouldBeFileAsync(response, expectedContent);
    }

    [Theory(DisplayName = "Get asset should serve the shared bundle when a language folder lacks it, since the catalog is remapped without languages for ")]
    [InlineData("a two letter language", "fr")]
    [InlineData("a language with a region", "zh-Hans")]
    public async Task Test2(string _, string language)
    {
        When("I get a shared bundle through a language folder");
        var response = await GetAssetAsync($"Android/{CatalogHash}/{language}/{SharedBundle}");

        Then("I expect the shared bundle");
        await ShouldBeFileAsync(response, "shared bundle");
    }

    [Fact(DisplayName = "Get asset should serve an Android bundle from the APK asset pack when the CDN directory lacks it")]
    public async Task Test3()
    {
        When("I get a bundle that only the asset pack has");
        var response = await GetAssetAsync($"Android/{CatalogHash}/{AssetPackBundle}");

        Then("I expect the asset pack's bundle");
        await ShouldBeFileAsync(response, "asset pack bundle");
    }

    [Fact(DisplayName = "Get asset should serve a per-language bundle from the APK asset pack when neither CDN folder has it")]
    public async Task Test4()
    {
        When("I get an asset pack bundle through a language folder");
        var response = await GetAssetAsync($"Android/{CatalogHash}/en/{AssetPackBundle}");

        Then("I expect the asset pack's bundle");
        await ShouldBeFileAsync(response, "asset pack bundle");
    }

    [Theory(DisplayName = "Get asset should return not found when ")]
    [InlineData("no directory has the file and its hash folder holds more than one file", $"Android/{CatalogHash}/44444444444444444444444444444444.bundle")]
    [InlineData("no directory has the file or its hash folder", "Android/77777777777777777777777777777777/44444444444444444444444444444444.bundle")]
    [InlineData("only the asset pack has a file outside the Android folder", "notices-in-pack.txt")]
    [InlineData("a language folder bundle exists nowhere", $"Android/{CatalogHash}/en/44444444444444444444444444444444.bundle")]
    public async Task Test5(string _, string relativePath)
    {
        When("I get the asset");
        var response = await GetAssetAsync(relativePath);

        Then("I expect not found");
        response.ShouldBeNotFound();
    }

    [Theory(DisplayName = "Get asset should return not found for a path that reaches the endpoint with parent segments and climbs out of ")]
    [InlineData("the CDN directory", $"../{OutsideFile}")]
    [InlineData("the asset pack directory", $"Android/../../{OutsideFile}")]
    public async Task Test6(string _, string relativePath)
    {
        Given("a request whose path keeps its parent segments, as a server that does not normalize paths would pass it on");
        void RawRequest(HttpContext context)
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = $"/assets/{relativePath}";
        }

        When("I get the asset through that path");
        var context = await _server.SendAsync(RawRequest, TestContext.Current.CancellationToken);

        Then("I expect not found instead of the outside file");
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    [Theory(DisplayName = "Get asset should serve the only file in the bundle's hash folder when the CDN lacks the name, since a bundle keeps its content hash when a later catalog renames it, for ")]
    [InlineData("a shared bundle", $"Android/{RenamedBundleHash}/77777777777777777777777777777777.bundle")]
    [InlineData("a bundle in a language folder", $"Android/{RenamedBundleHash}/en/77777777777777777777777777777777.bundle")]
    public async Task Test7(string _, string relativePath)
    {
        When("I get a bundle by the name the APK's catalog gives it");
        var response = await GetAssetAsync(relativePath);

        Then("I expect the bundle that has the same hash");
        await ShouldBeFileAsync(response, "renamed bundle");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetAssetAsync(string relativePath) =>
        _httpClient.GetAsync($"/assets/{relativePath}", TestContext.Current.CancellationToken);

    private static async Task ShouldBeFileAsync(HttpResponseMessage response, string expectedContent)
    {
        response.ShouldBeOk();
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        (await response.Content.ReadAsStringAsync()).Should().Be(expectedContent);
    }

    #endregion
}
