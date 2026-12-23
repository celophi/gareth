using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Limits;

public sealed class AssetBudget(IOptions<LimitsOptions> limits, TimeProvider timeProvider)
{
    private const long BytesPerMegabyte = 1_000_000;
    private const int AddressesKeptBeforeSweep = 10_000;

    private readonly ConcurrentDictionary<string, AssetDownloads> _downloads = new();

    public TimeSpan? TryTake(string address, long bytes)
    {
        var budget = limits.Value.AssetMegabytesPerDay * BytesPerMegabyte;
        if (budget <= 0)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        SweepOtherDays(today);

        var refused = false;
        _downloads.AddOrUpdate(
            address,
            _ => new AssetDownloads(today, bytes),
            (_, downloads) =>
            {
                var sent = downloads.Day == today ? downloads.Bytes : 0;
                refused = sent >= budget;
                return refused ? downloads : new AssetDownloads(today, sent + bytes);
            });

        return refused ? today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - now.UtcDateTime : null;
    }

    private void SweepOtherDays(DateOnly today)
    {
        if (_downloads.Count < AddressesKeptBeforeSweep)
        {
            return;
        }

        foreach (var (address, downloads) in _downloads)
        {
            if (downloads.Day != today)
            {
                _downloads.TryRemove(address, out _);
            }
        }
    }
}
