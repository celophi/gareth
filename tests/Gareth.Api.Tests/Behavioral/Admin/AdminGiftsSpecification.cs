using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminGiftsSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly HttpClient _httpClient;

    public AdminGiftsSpecification()
    {
        var masterDataMock = _context.Mock<IMasterDataProvider>();
        masterDataMock.Setup(a => a.InventoryItems).Returns(
        [
            new InventoryItemMasterInfo(1120001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1020001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1080002, 99999, ReleaseWindow.Never),
        ]);
        masterDataMock.Setup(a => a.ObtainableCharacters).Returns(
        [
            new ObtainableMasterInfo(600210102002, "Amanda", 2, ReleaseWindow.Always),
            new ObtainableMasterInfo(600210501001, "Shiloh (Encounter Sprung from a Seed)", 4, ReleaseWindow.Always),
            new ObtainableMasterInfo(600210302001, "Angela (Magic Power in Bloom)", 4, ReleaseWindow.Always),
        ]);
        masterDataMock.Setup(a => a.ObtainableMemoryGems).Returns([new ObtainableMasterInfo(4001010003, null, 2, ReleaseWindow.Always)]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin gifts should list what can be sent by kind, best allies first, and the reasons the game has words for")]
    public async Task Test1()
    {
        When("I list the gifts");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/gifts");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect every kind with names, without the ticket that is not out, and a number for the gem without a name");
        var options = await response.ReadContentAsAsync<GiftOptions>();
        options.Gifts.Should().Equal(
            new GiftOption(GiftKind.SpiritCrystals, 0, "Spirit Crystals", "Spirit Crystals", 1_000_000),
            new GiftOption(GiftKind.Lucre, 401010001, "Lucre", "Lucre", 10_000_000),
            new GiftOption(GiftKind.Item, 1020001, "Experience Tome (S)", "Experience Tomes", 99999),
            new GiftOption(GiftKind.Item, 1120001, "Health Serum", "Serums", 99999),
            new GiftOption(GiftKind.Ally, 600210302001, "Angela (Magic Power in Bloom)", "4★", 10),
            new GiftOption(GiftKind.Ally, 600210501001, "Shiloh (Encounter Sprung from a Seed)", "4★", 10),
            new GiftOption(GiftKind.Ally, 600210102002, "Amanda", "2★", 10),
            new GiftOption(GiftKind.MemoryGem, 4001010003, "Number 4001010003", "2★", 10));
        options.Reasons.Should().Equal(
            new GiftReasonOption(430000560000, "Gift from EoM Production Team"),
            new GiftReasonOption(430000000002, "Reward"),
            new GiftReasonOption(430000900000, "App issue resolution gift"),
            new GiftReasonOption(430000900001, "App maintenance completion gift"));
    }
}
