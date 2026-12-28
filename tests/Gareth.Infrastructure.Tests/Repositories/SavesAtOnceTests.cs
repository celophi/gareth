using Gareth.Application.Coop;
using Gareth.Application.Identity;
using Gareth.Application.Quests;
using Gareth.Domain.Friends;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Repositories;
using static Gareth.Infrastructure.Tests.Common.TestCoopRooms;

namespace Gareth.Infrastructure.Tests.Repositories;

public sealed class SavesAtOnceTests(MongoDbContainerFixture mongoDb) : IClassFixture<MongoDbContainerFixture>, IAsyncLifetime
{
    private const int Host = 1;
    private const string Password = "mVGZwWJL";

    private readonly MongoGameDatabaseProvider _database = new(mongoDb.ConnectionStringFor($"gareth-tests-{Guid.NewGuid():N}"));
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    public async ValueTask InitializeAsync()
    {
        _timeProviderMock.Setup(a => a.GetUtcNow()).Returns(Defaults.UtcNow);
        await _database.InitializeAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        _database.Dispose();

        return ValueTask.CompletedTask;
    }

    [Fact(DisplayName = "Joining a co-op room should keep every guest, each in their own seat, when five join at once")]
    public async Task Test1()
    {
        Given("an open room for six, and five players");
        await _database.InsertCoopRoomAsync(Room(host: Host) with { MaxUserCount = 6 });
        long[] guests = [2, 3, 4, 5, 6];
        foreach (var number in guests)
        {
            await _database.InsertPlayerIfAbsentAsync(new PlayerDataModel { Number = number, RegisteredAt = Defaults.RegisteredAtUnixSeconds });
        }

        When("they all join it at once");
        await Task.WhenAll(guests.Select(number => CoopService().JoinAsync(UserId.For(AccountNumber.From(number)), RoomNumber)));

        Then("I expect all five in the room, in seats 1 to 5");
        var room = await _database.GetCoopRoomAsync(RoomId);
        room!.Guests.Select(guest => guest.Number).Should().BeEquivalentTo(guests);
        room.Guests.Select(guest => guest.Seat).Should().BeEquivalentTo([1, 2, 3, 4, 5]);
    }

    [Fact(DisplayName = "A transfer password should be tried at most five times, however many wrong ones are sent at once")]
    public async Task Test2()
    {
        Given("a transfer code with a password");
        var service = DataTransferService();
        var account = DeviceAccount.Register(AccountNumber.From(3), GglUuid.New(Guid.NewGuid()), Defaults.DeviceId, DevicePublicKey.Parse(Defaults.DevicePublicKey), Defaults.UtcNow);
        var code = (await service.IssueCodeAsync(account, renew: false)).Code;
        await service.SetPasswordAsync(account, Password);

        When("I send 60 wrong passwords at once");
        var answers = await Task.WhenAll(Enumerable.Range(0, 60).Select(number => AnswerOfAsync(() => service.VerifyAsync(code, $"wrong {number}"))));

        Then("I expect as many counted as were called wrong, and never more than five");
        var counted = (await _database.GetDataTransferByNumberAsync(3))!.FailedTries;
        counted.Should().BeInRange(1, DataTransfer.MaxFailedTries);
        answers.Count(answer => answer == GameErrorType.TransferPasswordWrong).Should().Be(counted);
        answers.Should().OnlyContain(answer =>
            answer == GameErrorType.TransferPasswordWrong || answer == GameErrorType.TransferLocked || answer == GameErrorType.ChangedConcurrently);
    }

    private static async Task<GameErrorType?> AnswerOfAsync(Func<Task> verify)
    {
        try
        {
            await verify();

            return null;
        }
        catch (GameException exception)
        {
            return exception.ErrorType;
        }
    }

    private CoopService CoopService() => new(
        new CoopRoomRepository(_database),
        new PlayerRepository(_database),
        new Mock<IFriendshipRepository>().Object,
        new Mock<IQuestService>().Object,
        new Mock<IMasterDataProvider>().Object,
        new Mock<IRandomProvider>().Object,
        new Mock<IGuidProvider>().Object,
        _timeProviderMock.Object);

    private DataTransferService DataTransferService()
    {
        var guidProviderMock = new Mock<IGuidProvider>();
        guidProviderMock.Setup(a => a.NewGuid()).Returns(Guid.NewGuid);

        return new DataTransferService(
            new DataTransferRepository(_database),
            new DeviceAccountRepository(_database),
            new PlayerRepository(_database),
            guidProviderMock.Object,
            _timeProviderMock.Object);
    }
}
