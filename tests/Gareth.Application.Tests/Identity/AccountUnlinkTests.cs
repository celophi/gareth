using Gareth.Application.Identity;
using Gareth.Domain.Friends;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Tests.Identity;

public class AccountUnlinkTests
{
    private readonly Mock<IDeviceAccountRepository> _deviceAccountRepositoryMock = new();
    private readonly Mock<IDataTransferRepository> _dataTransferRepositoryMock = new();
    private readonly Mock<IFriendshipRepository> _friendshipRepositoryMock = new();

    private IdentityService IdentityService() => new(
        _deviceAccountRepositoryMock.Object,
        _dataTransferRepositoryMock.Object,
        _friendshipRepositoryMock.Object,
        new Mock<IReceivedRequestProvider>().Object,
        new Mock<IGuidProvider>().Object,
        new Mock<TimeProvider>().Object);

    [Fact(DisplayName = "Unlinking an account no device has should fail and hand out no number")]
    public async Task Test1()
    {
        Given("no account has number 1");
        _deviceAccountRepositoryMock
            .Setup(a => a.GetByNumberAsync(AccountNumber.From(Defaults.AccountNumber)))
            .ReturnsAsync((DeviceAccount?)null);

        When("I unlink account 1");
        var unlink = () => IdentityService().UnlinkAsync(AccountNumber.From(Defaults.AccountNumber));

        Then("I expect an account not found error and no number used");
        (await unlink.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.AccountNotFound);
        _deviceAccountRepositoryMock.Verify(a => a.NextNumberAsync(), Times.Never());
    }

    [Fact(DisplayName = "Unlinking an account another request gives back meanwhile should fail and keep the transfer code and friends")]
    public async Task Test2()
    {
        Given("an account that cannot be moved, because another request gave it back");
        var account = DeviceAccount.Register(
            AccountNumber.From(Defaults.AccountNumber), GglUuid.New(Guid.NewGuid()), Defaults.DeviceId, DevicePublicKey.Parse(Defaults.DevicePublicKey), Defaults.UtcNow);
        _deviceAccountRepositoryMock.Setup(a => a.GetByNumberAsync(account.Number)).ReturnsAsync(account);
        _deviceAccountRepositoryMock.Setup(a => a.NextNumberAsync()).ReturnsAsync(AccountNumber.From(7));
        _deviceAccountRepositoryMock.Setup(a => a.TryMoveAsync(account.Number, It.IsAny<DeviceAccount>())).ReturnsAsync(false);

        When("I unlink it");
        var unlink = () => IdentityService().UnlinkAsync(account.Number);

        Then("I expect a changed concurrently error and nothing deleted");
        (await unlink.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.ChangedConcurrently);
        _dataTransferRepositoryMock.Verify(a => a.DeleteAsync(It.IsAny<AccountNumber>()), Times.Never());
        _friendshipRepositoryMock.Verify(a => a.DeleteAllOfAsync(It.IsAny<AccountNumber>()), Times.Never());
    }
}
