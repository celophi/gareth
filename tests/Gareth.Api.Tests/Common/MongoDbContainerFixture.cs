using Testcontainers.MongoDb;

namespace Gareth.Api.Tests.Common;

public sealed class MongoDbContainerFixture : IAsyncLifetime
{
    public const string Image = "mongo:8.0";

    private readonly MongoDbContainer _container = new MongoDbBuilder(Image).Build();

    public string ConnectionStringFor(string databaseName)
    {
        var url = new UriBuilder(_container.GetConnectionString()) { Path = databaseName };
        url.Query = string.Join('&', new[] { url.Query.TrimStart('?'), "authSource=admin" }.Where(part => part.Length > 0));

        return url.Uri.ToString();
    }

    public ValueTask InitializeAsync() => new(_container.StartAsync());

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
