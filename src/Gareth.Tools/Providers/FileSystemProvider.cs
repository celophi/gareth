namespace Gareth.Tools.Providers;

public sealed class FileSystemProvider : IFileSystemProvider
{
    public bool DirectoryExists(string path) => Directory.Exists(path);

    public bool FileExists(string path) => File.Exists(path);

    public IReadOnlyList<string> FilesIn(string directory) =>
        Directory.GetFiles(directory).Order(StringComparer.Ordinal).ToList();

    public long SizeOf(string path)
    {
        using var stream = File.OpenRead(path);
        return stream.Length;
    }

    public Stream OpenRead(string path) => File.OpenRead(path);

    public Stream Create(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        return new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
    }

    public void Move(string source, string destination) => File.Move(source, destination, overwrite: true);

    public void Delete(string path) => File.Delete(path);

    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken) =>
        File.ReadAllTextAsync(path, cancellationToken);

    public async Task WriteAllTextAsync(string path, string contents, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await File.WriteAllTextAsync(path, contents, cancellationToken);
    }
}
