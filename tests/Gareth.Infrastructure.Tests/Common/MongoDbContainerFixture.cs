using DotNet.Testcontainers.Builders;
using Testcontainers.MongoDb;

namespace Gareth.Infrastructure.Tests.Common;

public sealed class MongoDbContainerFixture : IAsyncLifetime
{
    public const string Image = "mongo:8.0";

    private MongoDbContainer? _container;
    private string? _whyUnavailable;

    public string ConnectionStringFor(string databaseName)
    {
        Assert.SkipWhen(_container is null, $"Docker is not running here, so the MongoDB tests are skipped: {_whyUnavailable}");
        var url = new UriBuilder(_container!.GetConnectionString()) { Path = databaseName };
        url.Query = string.Join('&', new[] { url.Query.TrimStart('?'), "authSource=admin" }.Where(part => part.Length > 0));

        return url.Uri.ToString();
    }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _container = new MongoDbBuilder(Image).Build();
            await _container.StartAsync();
        }
        catch (DockerUnavailableException exception) when (Environment.GetEnvironmentVariable("CI") != "true")
        {
            _container = null;
            _whyUnavailable = exception.Message;
        }
    }

    public ValueTask DisposeAsync() => _container?.DisposeAsync() ?? ValueTask.CompletedTask;
}
