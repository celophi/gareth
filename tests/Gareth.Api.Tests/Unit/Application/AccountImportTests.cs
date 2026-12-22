using Gareth.Application.Identity;
using Gareth.Domain.Friends;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Application;

public class AccountImportTests
{
    private readonly Mock<IDeviceAccountRepository> _deviceAccountRepositoryMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    public AccountImportTests()
    {
        _timeProviderMock.Setup(a => a.GetUtcNow()).Returns(Defaults.UtcNow);
    }

    private IdentityService IdentityService() => new(
        _deviceAccountRepositoryMock.Object,
        new Mock<IDataTransferRepository>().Object,
        new Mock<IFriendshipRepository>().Object,
        new Mock<IReceivedRequestProvider>().Object,
        new Mock<IGuidProvider>().Object,
        _timeProviderMock.Object);

    [Fact(DisplayName = "Importing an account number that another uuid owns should fail as an invalid import")]
    public async Task Test1()
    {
        Given("account 1 already belongs to another uuid");
        _deviceAccountRepositoryMock
            .Setup(a => a.GetByNumberAsync(AccountNumber.From(Defaults.AccountNumber)))
            .ReturnsAsync(DeviceAccount.Import(
                AccountNumber.From(Defaults.AccountNumber),
                GglUuid.Parse("00000000000000000000000000000001"),
                Defaults.DeviceId,
                DevicePublicKey.Parse(Defaults.DevicePublicKey),
                Defaults.RegisteredAt));

        When("I import a new uuid as account 1");
        var import = () => IdentityService().ImportAsync(Defaults.Uuid, Defaults.AccountNumber, Defaults.DeviceId, Defaults.DevicePublicKey);

        Then("I expect an invalid import error and nothing added");
        (await import.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.ImportInvalid);
        _deviceAccountRepositoryMock.Verify(a => a.AddAsync(It.IsAny<DeviceAccount>()), Times.Never());
    }
}
