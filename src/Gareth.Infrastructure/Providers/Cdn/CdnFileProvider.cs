namespace Gareth.Infrastructure.Providers.Cdn;

internal sealed class CdnFileProvider : ICdnFileProvider
{
    public bool FileExists(string path) => File.Exists(path);

    public long SizeOf(string path) => new FileInfo(path).Length;
}
