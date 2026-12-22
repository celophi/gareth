using Gareth.Application.Identity;
using Gareth.Domain.Friends;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Application;

public class AccountUnlinkTests
{
    private readonly Mock<IDeviceAccountRepository> _deviceAccountRepositoryMock = new();

    private IdentityService IdentityService() => new(
        _deviceAccountRepositoryMock.Object,
        new Mock<IDataTransferRepository>().Object,
        new Mock<IFriendshipRepository>().Object,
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
}
