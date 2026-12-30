using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class GiftBoxMapping
{
    public static PlayerDataModel WithGiftBox(this PlayerDataModel data, Player player) => data with
    {
        Gifts = [.. player.Gifts.Select(gift => new GiftDataModel
        {
            GiftId = gift.GiftId,
            RewardType = (int)gift.RewardType,
            ItemId = gift.ItemId,
            ItemCount = gift.ItemCount,
            MasterReasonId = gift.MasterReasonId,
            RegisteredAt = gift.RegisteredAt.ToUnixTimeSeconds(),
            ReceivedAt = gift.ReceivedAt?.ToUnixTimeSeconds(),
        })],
        GiftSequence = player.LastGiftNumber,
        LaunchBonusesIssued = player.LaunchBonusesIssued,
        ExtendCharacterCount = player.Extensions.Characters,
        ExtendMemoryGemCount = player.Extensions.MemoryGems,
        ExtendEquipmentCount = player.Extensions.Equipments,
    };

    public static GiftBox GiftBoxOf(PlayerDataModel data) => new(
        data.Gifts.Select(gift => new GiftRecord(
            gift.GiftId,
            (RewardType)gift.RewardType,
            gift.ItemId,
            gift.ItemCount,
            gift.MasterReasonId,
            UnixTime.From(gift.RegisteredAt),
            UnixTime.FromOrNull(gift.ReceivedAt))),
        new PossessionExtensions(data.ExtendCharacterCount, data.ExtendMemoryGemCount, data.ExtendEquipmentCount),
        data.GiftSequence);
}
