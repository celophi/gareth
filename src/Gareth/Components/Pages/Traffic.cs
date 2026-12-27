using System.Globalization;
using Gareth.Shared;

namespace Gareth.Components.Pages;

public sealed record Traffic(
    int Count,
    int Failed,
    double OkPercent,
    double Median,
    double Slowest,
    string Line,
    string Area,
    IReadOnlyList<(string X, string Y)> Failures)
{
    public const int ChartWidth = 1000;
    public const int ChartHeight = 200;

    private const double ChartTop = 12;
    private const double SmallestScale = 0.1;
    private const int FirstRefusedStatus = 400;

    public static Traffic Of(IReadOnlyList<RequestLogEntry> newestFirst)
    {
        var oldestFirst = newestFirst.Reverse().ToList();
        var slowest = Math.Max(oldestFirst.Max(request => request.DurationMilliseconds), SmallestScale);
        var step = oldestFirst.Count == 1 ? 0 : (double)ChartWidth / (oldestFirst.Count - 1);
        var points = oldestFirst
            .Select((request, index) => (
                X: oldestFirst.Count == 1 ? ChartWidth / 2.0 : index * step,
                Y: ChartHeight - ((ChartHeight - ChartTop) * request.DurationMilliseconds / slowest),
                Failed: request.StatusCode >= FirstRefusedStatus))
            .ToList();
        var line = string.Join(' ', points.Select(point => $"{Number(point.X)},{Number(point.Y)}"));
        var sorted = oldestFirst.Select(request => request.DurationMilliseconds).Order().ToList();
        var failed = points.Count(point => point.Failed);

        return new Traffic(
            oldestFirst.Count,
            failed,
            100.0 * (oldestFirst.Count - failed) / oldestFirst.Count,
            sorted[sorted.Count / 2],
            sorted[^1],
            line,
            $"M{Number(points[0].X)},{ChartHeight} L{line.Replace(" ", " L", StringComparison.Ordinal)} L{Number(points[^1].X)},{ChartHeight} Z",
            [.. points.Where(point => point.Failed).Select(point => (Number(point.X), Number(point.Y)))]);
    }

    private static string Number(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
