using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace Gareth.Api.Tests.Common;

public sealed class BehavioralTestContext<TEntryPoint>(Dictionary<string, object> commandLineArguments) : IMockSource, IDisposable
    where TEntryPoint : class
{
    private readonly Dictionary<Type, Mock> _mocks = [];
    private ConfigurableWebApplicationFactory<TEntryPoint>? _webApplicationFactory;
    private HttpClient? _client;

    public Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class
    {
        if (_mocks.TryGetValue(typeof(T), out var existingMock))
        {
            existingMock.Reset();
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

    public HttpClient CreateClient() =>
        _client ??= ApplicationFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false,
            AllowAutoRedirect = false,
        });

    public TestServer Server
    {
        get
        {
            CreateClient();
            return ApplicationFactory.Server;
        }
    }

    private ConfigurableWebApplicationFactory<TEntryPoint> ApplicationFactory =>
        _webApplicationFactory ??= WithoutRealBoundaries(new ConfigurableWebApplicationFactory<TEntryPoint>(
            ConfigurableWebApplicationFactoryOptions.CreateDefaultBehavioralOptions(commandLineArguments)));

    private static ConfigurableWebApplicationFactory<TEntryPoint> WithoutRealBoundaries(ConfigurableWebApplicationFactory<TEntryPoint> factory)
    {
        factory.ConfigureTestServices(services =>
        {
            services.ReplaceAllWithSingleton(new Mock<IGameDatabaseProvider>(MockBehavior.Strict).Object);
            services.ReplaceAllWithSingleton(new Mock<IResponseSigningProvider>(MockBehavior.Strict).Object);
            services.ReplaceAllWithSingleton<IReceivedRequestProvider>(new InMemoryReceivedRequestProvider());
        });

        return factory;
    }

    public void Dispose()
    {
        _client?.Dispose();
        _webApplicationFactory?.Dispose();
    }
}
