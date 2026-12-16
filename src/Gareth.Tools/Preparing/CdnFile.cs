using System.IO.Compression;

namespace Gareth.Tools.Preparing;

public sealed record CdnFile(ZipArchiveEntry Source, string DownloadPath);
