using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace Gareth.Api.Tests.Common;

public class BehavioralTestContextFixture<TEntryPoint> : IDisposable
    where TEntryPoint : class
{
    private readonly Dictionary<Type, Mock> _mocks = [];
    private ConfigurableWebApplicationFactory<TEntryPoint>? _webApplicationFactory;
    private HttpClient? _client;

    protected virtual Dictionary<string, object>? CommandLineArguments() => default;

    public Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class
    {
        if (_mocks.TryGetValue(typeof(T), out var existingMock))
        {
            existingMock.ResetBehavioral();
            return (Mock<T>)existingMock;
        }

        if (_client is not null)
        {
            throw new InvalidOperationException(
                $"Unable to find mock for type '{typeof(T).FullName}'. New mocks cannot be created once '{nameof(CreateClient)}' has been invoked. " +
                "Please make sure you mock out all items in the constructor of your specification file.");
        }

        var mock = ApplicationFactory.Mock<T>(behavior);
        _mocks[typeof(T)] = mock;

        return mock;
    }

    public HttpClient CreateClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        HandleCookies = false,
        AllowAutoRedirect = false,
    });

    public HttpClient CreateClient(WebApplicationFactoryClientOptions options) =>
        _client ??= ApplicationFactory.CreateClient(options);

    public TestServer Server
    {
        get
        {
            CreateClient();
            return ApplicationFactory.Server;
        }
    }

    private ConfigurableWebApplicationFactory<TEntryPoint> ApplicationFactory =>
        _webApplicationFactory ??= new ConfigurableWebApplicationFactory<TEntryPoint>(
            ConfigurableWebApplicationFactoryOptions.CreateDefaultBehavioralOptions(CommandLineArguments()));

    public void Dispose()
    {
        _client?.Dispose();
        _webApplicationFactory?.Dispose();
        GC.SuppressFinalize(this);
    }
}
