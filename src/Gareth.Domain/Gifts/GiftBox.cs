using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public sealed class GiftBox
{
    public const int CharacterExtendsType = 1;
    public const int MemoryGemExtendsType = 2;
    public const int EquipmentExtendsType = 3;

    private static readonly Dictionary<int, (string Name, string Prefix)> PossessionKinds = new()
    {
        [CharacterExtendsType] = ("character", "CHARACTER"),
        [MemoryGemExtendsType] = ("memory gem", "MEMORY_GEM"),
        [EquipmentExtendsType] = ("equipment", "EQUIPMENT"),
    };

    private const string GiftIdPrefix = "g";

    private readonly List<GiftRecord> _gifts;

    public GiftBox(IEnumerable<GiftRecord> gifts, PossessionExtensions extensions, int lastGiftNumber)
    {
        List<GiftRecord> all = [.. gifts];
        _gifts = [.. all.Where(gift => !gift.IsReceived)];
        Extensions = extensions;
        LastGiftNumber = Math.Max(lastGiftNumber, RecordIds.HighestOf(all.Select(gift => gift.GiftId), GiftIdPrefix));
    }

    public static GiftBox Empty => new([], PossessionExtensions.None, 0);

    public PossessionExtensions Extensions { get; private set; }

    public int LastGiftNumber { get; private set; }

    public IReadOnlyList<GiftRecord> Gifts => _gifts;

    public IReadOnlyList<GiftRecord> GiftsAt(DateTimeOffset now) => [.. _gifts.Where(gift => !gift.IsExpired(now))];

    internal int LimitOf(int extendsType, IMasterDataProvider masterDataProvider)
    {
        var prefix = PossessionKinds[extendsType].Prefix;
        var start = (int)masterDataProvider.DefineValueOf($"{prefix}_MAX_POSSESSION_COUNT_DEFAULT");
        var extensions = extendsType switch
        {
            CharacterExtendsType => Extensions.Characters,
            MemoryGemExtendsType => Extensions.MemoryGems,
            _ => Extensions.Equipments,
        };

        return start == 0 ? int.MaxValue : start + (extensions * (int)masterDataProvider.DefineValueOf($"{prefix}_EXTEND_POSSESSION_COUNT"));
    }

    internal (int Gems, string Purpose) PriceExtension(int extendsType, IMasterDataProvider masterDataProvider)
    {
        if (!PossessionKinds.TryGetValue(extendsType, out var kind))
        {
            throw new GameException(GameErrorType.PossessionExtendInvalid, $"There is no box of type {extendsType}.");
        }

        var limit = LimitOf(extendsType, masterDataProvider);
        var maximum = (int)masterDataProvider.DefineValueOf($"{kind.Prefix}_MAX_POSSESSION_COUNT");

        return limit < maximum
            ? ((int)masterDataProvider.DefineValueOf($"{kind.Prefix}_EXTEND_POSSESSION_REQUIRED_GEM"), $"Extending the {kind.Name} box")
            : throw new GameException(
                GameErrorType.PossessionExtendLimitReached, $"The {kind.Name} box holds {limit}, which is the most it can hold.");
    }

    internal void Extend(int extendsType) =>
        Extensions = extendsType switch
        {
            CharacterExtendsType => Extensions with { Characters = Extensions.Characters + 1 },
            MemoryGemExtendsType => Extensions with { MemoryGems = Extensions.MemoryGems + 1 },
            _ => Extensions with { Equipments = Extensions.Equipments + 1 },
        };

    internal GiftRecord GiftOf(string giftId) =>
        _gifts.FirstOrDefault(gift => gift.GiftId == giftId)
            ?? throw new GameException(GameErrorType.GiftNotFound, $"The player has no gift {giftId} to receive.");

    internal GiftRecord TakeOut(GiftRecord gift, DateTimeOffset now)
    {
        _gifts.Remove(gift);

        return gift with { ReceivedAt = now };
    }

    internal GiftRecord Hold(RewardType rewardType, long itemId, DateTimeOffset now) =>
        Send(rewardType, itemId, 1, GiftReasons.OverPossession, now);

    internal void Send(OperatorGift gift, DateTimeOffset now)
    {
        var isOneByOne = gift.RewardType is RewardType.Character or RewardType.MemoryGem;
        foreach (var count in isOneByOne ? Enumerable.Repeat(1, gift.Count) : [gift.Count])
        {
            Send(gift.RewardType, gift.ItemId, count, gift.MasterReasonId, now);
        }
    }

    internal void DropExpired(DateTimeOffset now) => _gifts.RemoveAll(gift => gift.IsExpired(now));

    internal GiftRecord Send(RewardType rewardType, long itemId, int itemCount, long masterReasonId, DateTimeOffset now)
    {
        DropExpired(now);
        LastGiftNumber++;
        var gift = new GiftRecord($"{GiftIdPrefix}{LastGiftNumber:D8}", rewardType, itemId, itemCount, masterReasonId, now);
        _gifts.Add(gift);

        return gift;
    }
}
