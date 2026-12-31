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

    [Fact(DisplayName = "Unlinking an account another request gives back meanwhile should fail, with the transfer code and friends already removed")]
    public async Task Test2()
    {
        Given("an account that cannot be moved, because another request gave it back");
        var account = StoredAccount();
        _deviceAccountRepositoryMock.Setup(a => a.TryMoveAsync(account.Number, It.IsAny<DeviceAccount>())).ReturnsAsync(false);

        When("I unlink it");
        var unlink = () => IdentityService().UnlinkAsync(account.Number);

        Then("I expect a changed concurrently error, and only the account itself left to move");
        (await unlink.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.ChangedConcurrently);
        _dataTransferRepositoryMock.Verify(a => a.DeleteAsync(account.Number), Times.Once());
        _friendshipRepositoryMock.Verify(a => a.DeleteAllOfAsync(account.Number), Times.Once());
    }

    [Fact(DisplayName = "Unlinking an account whose friends cannot be removed should leave the account where it is, so the player can try again")]
    public async Task Test3()
    {
        Given("an account, and a database that stops while it removes the friends");
        var account = StoredAccount();
        _friendshipRepositoryMock.Setup(a => a.DeleteAllOfAsync(account.Number)).ThrowsAsync(new TimeoutException());

        When("I unlink it");
        var unlink = () => IdentityService().UnlinkAsync(account.Number);

        Then("I expect the failure, and the account not moved");
        await unlink.Should().ThrowAsync<TimeoutException>();
        _deviceAccountRepositoryMock.Verify(a => a.TryMoveAsync(It.IsAny<AccountNumber>(), It.IsAny<DeviceAccount>()), Times.Never());
    }

    [Fact(DisplayName = "Unlinking an account whose transfer code cannot be cancelled should leave the account where it is, so the player can try again")]
    public async Task Test4()
    {
        Given("an account, and a database that stops while it cancels the transfer code");
        var account = StoredAccount();
        _dataTransferRepositoryMock.Setup(a => a.DeleteAsync(account.Number)).ThrowsAsync(new TimeoutException());

        When("I unlink it");
        var unlink = () => IdentityService().UnlinkAsync(account.Number);

        Then("I expect the failure, and the account not moved");
        await unlink.Should().ThrowAsync<TimeoutException>();
        _deviceAccountRepositoryMock.Verify(a => a.TryMoveAsync(It.IsAny<AccountNumber>(), It.IsAny<DeviceAccount>()), Times.Never());
    }

    #region Helpers

    private DeviceAccount StoredAccount()
    {
        var account = DeviceAccount.Register(
            AccountNumber.From(Defaults.AccountNumber), GglUuid.New(Guid.NewGuid()), Defaults.DeviceId, DevicePublicKey.Parse(Defaults.DevicePublicKey), Defaults.UtcNow);
        _deviceAccountRepositoryMock.Setup(a => a.GetByNumberAsync(account.Number)).ReturnsAsync(account);
        _deviceAccountRepositoryMock.Setup(a => a.NextNumberAsync()).ReturnsAsync(AccountNumber.From(7));

        return account;
    }

    #endregion
}
