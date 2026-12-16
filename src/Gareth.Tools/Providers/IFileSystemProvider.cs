namespace Gareth.Tools.Providers;

public interface IFileSystemProvider
{
    bool DirectoryExists(string path);

    bool FileExists(string path);

    IReadOnlyList<string> FilesIn(string directory);

    long SizeOf(string path);

    Stream OpenRead(string path);

    Stream Create(string path);

    void Move(string source, string destination);

    void Delete(string path);

    Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken);

    Task WriteAllTextAsync(string path, string contents, CancellationToken cancellationToken);
}
