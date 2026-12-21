using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public sealed class GiftBox(IEnumerable<GiftRecord> gifts, PossessionExtensions extensions)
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

    private readonly List<GiftRecord> _gifts = [.. gifts];

    public static GiftBox Empty => new([], PossessionExtensions.None);

    public PossessionExtensions Extensions { get; private set; } = extensions;

    public IReadOnlyList<GiftRecord> Gifts => _gifts;

    public IReadOnlyList<GiftRecord> Unreceived => [.. _gifts.Where(gift => !gift.IsReceived)];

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

    internal GiftRecord UnreceivedGift(string giftId) =>
        _gifts.FirstOrDefault(gift => gift.GiftId == giftId && !gift.IsReceived)
            ?? throw new GameException(GameErrorType.GiftNotFound, $"The player has no gift {giftId} to receive.");

    internal GiftRecord MarkReceived(GiftRecord gift, DateTimeOffset now)
    {
        var index = _gifts.IndexOf(gift);
        _gifts[index] = gift with { ReceivedAt = now };

        return _gifts[index];
    }

    internal GiftRecord Hold(RewardType rewardType, long itemId, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        Send(rewardType, itemId, 1, masterDataProvider.DefineValueOf(Defines.GiftOverPossessionReason), now);

    internal GiftRecord Send(RewardType rewardType, long itemId, int itemCount, long masterReasonId, DateTimeOffset now)
    {
        var gift = new GiftRecord($"g{_gifts.Count + 1:D8}", rewardType, itemId, itemCount, masterReasonId, now);
        _gifts.Add(gift);

        return gift;
    }
}
