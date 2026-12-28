using Gareth.Domain.Abysses;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<AbyssRecord> StoredAbyssRecords => _abyssLog.Records;

    public IReadOnlyList<AbyssRecord> AbyssRecords(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        [.. masterDataProvider.Abysses().Where(abyss => abyss.Release.IsOpenAt(now, Region)).Select(abyss => _abyssLog.RecordOf(abyss, now, Region))];

    public AbyssRecord StartAbyss(long masterAbyssId, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        _abyssLog.Start(OpenAbyss(masterAbyssId, masterDataProvider, now), now, Region);

    public AbyssRecord GiveUpAbyss(long masterAbyssId, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        _abyssLog.GiveUp(OpenAbyss(masterAbyssId, masterDataProvider, now), now, Region);

    public AbyssRecord RecoverAbyss(long masterAbyssId, int quantity, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var abyss = OpenAbyss(masterAbyssId, masterDataProvider, now);
        var bought = _abyssLog.RecordOf(abyss, now, Region).DailyRecoveryChallengeCount;
        var record = _abyssLog.Recover(abyss, quantity, now, Region);
        var cost = Enumerable.Range(bought + 1, quantity).Sum(masterDataProvider.AbyssRecoveryPriceOf);
        _wallet.SpendGems(cost, "More tries in the Gingham Riftspire", $"Buying {quantity} tries for abyss {masterAbyssId}", now);

        return record;
    }

    private AbyssMasterInfo OpenAbyss(long masterAbyssId, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        masterDataProvider.FindAbyss(masterAbyssId) is { } abyss && abyss.Release.IsOpenAt(now, Region)
            ? abyss
            : throw new GameException(GameErrorType.AbyssNotFound, $"Abyss {masterAbyssId} doesn't exist or isn't open.");
}
