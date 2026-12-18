using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Settings;

public static class ContentPaths
{
    public static string Resolve(IHostEnvironment environment, string path) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(environment.ContentRootPath, path));
}
