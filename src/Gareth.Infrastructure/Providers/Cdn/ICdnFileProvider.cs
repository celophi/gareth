namespace Gareth.Infrastructure.Providers.Cdn;

public interface ICdnFileProvider
{
    bool FileExists(string path);

    long SizeOf(string path);
}
