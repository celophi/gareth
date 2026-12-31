using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Staminas;

public sealed class StaminaBars(StaminaGauge? normal, StaminaGauge? @event)
{
    public const int StarterStamina = 50;

    private const int DefaultRecoverySeconds = 300;

    public static StaminaBars Full => new(null, null);

    public StaminaGauge? Normal { get; private set; } = normal;

    public StaminaGauge? Event { get; private set; } = @event;

    internal Stamina StatusOf(bool isEvent, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        GaugeAt(isEvent, rankLevel, region, masterDataProvider, now).ToStamina(MaxOf(isEvent, rankLevel, masterDataProvider));

    internal int GemPriceOfNextRefill(bool isEvent, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(isEvent, rankLevel, region, masterDataProvider, now);
        var price = masterDataProvider.StaminaGemPriceOf(StaminaTypeOf(isEvent), gauge.RecoveryCountByGem + 1);

        return price > 0
            ? price
            : throw new GameException(
                GameErrorType.StaminaRecoveryInvalid, $"The player has used gems {gauge.RecoveryCountByGem} times today, the most there are prices for.");
    }

    internal void RefillWithGems(bool isEvent, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(isEvent, rankLevel, region, masterDataProvider, now);
        Store(isEvent, gauge with
        {
            Quantity = Math.Min(gauge.Quantity + (int)masterDataProvider.DefineValueOf(Defines.StaminaRecoveryAmount), CeilingOf(isEvent, masterDataProvider)),
            RecoveryCountByGem = gauge.RecoveryCountByGem + 1,
            LastUpdatedAt = now,
            LastRecoveredAt = now,
        });
    }

    internal StaminaItemMasterInfo ItemForRefill(
        StaminaRecovery recovery, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(recovery.IsEvent, rankLevel, region, masterDataProvider, now);
        var maxQuantity = MaxOf(recovery.IsEvent, rankLevel, masterDataProvider);
        var item = masterDataProvider.FindStaminaItem(recovery.MasterItemId);
        var mostUsable = item is { Value: > 0 } && gauge.Quantity < maxQuantity ? ((maxQuantity - gauge.Quantity) / item.Value) + 1 : 0;

        return item is not null && item.StaminaType == StaminaTypeOf(recovery.IsEvent) && recovery.Quantity > 0 && recovery.Quantity <= mostUsable
            ? item
            : throw new GameException(
                GameErrorType.StaminaRecoveryInvalid,
                $"Item {recovery.MasterItemId} cannot be used {recovery.Quantity} times on stamina {gauge.Quantity} of {maxQuantity}.");
    }

    internal void RefillWithItems(
        StaminaRecovery recovery, StaminaItemMasterInfo item, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(recovery.IsEvent, rankLevel, region, masterDataProvider, now);
        Store(recovery.IsEvent, gauge with
        {
            Quantity = Math.Min(gauge.Quantity + (item.Value * recovery.Quantity), CeilingOf(recovery.IsEvent, masterDataProvider)),
            RecoveryCountByItem = gauge.RecoveryCountByItem + recovery.Quantity,
            LastUpdatedAt = now,
            LastRecoveredAt = now,
        });
    }

    internal void Charge(QuestChapterMasterInfo chapter, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (chapter.ConsumeStamina <= 0)
        {
            return;
        }

        var ratio = masterDataProvider.QuestCampaignsOf(chapter.MasterQuestChapterId, chapter.MasterQuestEpisodeId)
            .Where(campaign => campaign.Release.IsOpenAt(now, region))
            .Select(campaign => campaign.ConsumeStaminaRatio)
            .DefaultIfEmpty(QuestCampaignMasterInfo.FullRatio)
            .Min();
        var cost = chapter.ConsumeStamina * ratio / QuestCampaignMasterInfo.FullRatio;
        if (cost <= 0)
        {
            return;
        }

        var gauge = GaugeAt(chapter.UsesEventStamina, rankLevel, region, masterDataProvider, now);
        if (gauge.Quantity < cost)
        {
            throw new GameException(
                GameErrorType.StaminaInsufficient, $"Chapter {chapter.MasterQuestChapterId} costs {cost} stamina; the player has {gauge.Quantity}.");
        }

        Store(chapter.UsesEventStamina, gauge with { Quantity = gauge.Quantity - cost });
    }

    internal void Refill(int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        foreach (var isEvent in new[] { false, true })
        {
            var gauge = GaugeAt(isEvent, rankLevel, region, masterDataProvider, now);
            Store(isEvent, gauge with { Quantity = Math.Max(gauge.Quantity, MaxOf(isEvent, rankLevel, masterDataProvider)), LastUpdatedAt = now });
        }
    }

    private static int StaminaTypeOf(bool isEvent) =>
        isEvent ? QuestChapterMasterInfo.EventStaminaType : QuestChapterMasterInfo.NormalStaminaType;

    private static int MaxOf(bool isEvent, int rankLevel, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.MaxStaminaOf(rankLevel, isEvent) is > 0 and var maxQuantity ? maxQuantity : StarterStamina;

    public static int CeilingOf(bool isEvent, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.DefineValueOf(isEvent ? Defines.EventStaminaMaxRecoveryCount : Defines.StaminaMaxRecoveryCount) is > 0 and var ceiling
            ? (int)ceiling
            : int.MaxValue;

    internal bool Edit(bool isEvent, BalanceEdit edit, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(isEvent, rankLevel, region, masterDataProvider, now);
        var storedQuantity = (isEvent ? Event : Normal)?.Quantity ?? gauge.Quantity;
        var isShownBeforeRecovery = edit.Expected >= storedQuantity && edit.Expected < gauge.Quantity;
        var current = isShownBeforeRecovery ? edit with { Expected = gauge.Quantity } : edit;
        if (!current.Changes(gauge.Quantity, CeilingOf(isEvent, masterDataProvider), GameErrorType.StaminaBalanceInvalid))
        {
            return false;
        }

        Store(isEvent, gauge with { Quantity = edit.Amount, LastUpdatedAt = now });
        return true;
    }

    private StaminaGauge GaugeAt(bool isEvent, int rankLevel, GameRegion region, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var maxQuantity = MaxOf(isEvent, rankLevel, masterDataProvider);
        var seconds = masterDataProvider.DefineValueOf(isEvent ? Defines.EventStaminaRecoveryTime : Defines.StaminaRecoveryTime);

        return ((isEvent ? Event : Normal) ?? StaminaGauge.Full(maxQuantity, now))
            .SettledAt(now, maxQuantity, seconds > 0 ? (int)seconds : DefaultRecoverySeconds, region);
    }

    private void Store(bool isEvent, StaminaGauge gauge)
    {
        if (isEvent)
        {
            Event = gauge;
        }
        else
        {
            Normal = gauge;
        }
    }
}
