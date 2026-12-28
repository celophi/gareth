using Gareth.Infrastructure.Providers.Database;

namespace Gareth.Infrastructure.Tests.Providers.Database;

public class DatabaseInitializerTests
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock = new();

    [Fact(DisplayName = "Database initializer should initialize the database when the host starts")]
    public async Task Test1()
    {
        Given("a database initializer");
        var initializer = new DatabaseInitializer(_gameDatabaseProviderMock.Object);

        When("the host starts");
        await initializer.StartAsync(TestContext.Current.CancellationToken);

        Then("I expect the database to have been initialized once");
        _gameDatabaseProviderMock.Verify(a => a.InitializeAsync(TestContext.Current.CancellationToken), Times.Once());
    }

    [Fact(DisplayName = "Database initializer should do nothing to the database when the host stops")]
    public async Task Test2()
    {
        Given("a database initializer");
        var initializer = new DatabaseInitializer(_gameDatabaseProviderMock.Object);

        When("the host stops");
        await initializer.StopAsync(TestContext.Current.CancellationToken);

        Then("I expect no database call");
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }
}
