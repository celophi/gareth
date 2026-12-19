using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const int DefaultStaminaRecoverySeconds = 300;
    private const string RecoveryTimeDefine = "STAMINA_RECOVERY_TIME";
    private const string EventRecoveryTimeDefine = "EVENT_STAMINA_RECOVERY_TIME";
    private const string RecoveryAmountDefine = "STAMINA_RECOVERY_AMOUNT";
    private const string MaxRecoveryCountDefine = "STAMINA_MAX_RECOVERY_COUNT";
    private const string EventMaxRecoveryCountDefine = "EVENT_STAMINA_MAX_RECOVERY_COUNT";

    public StaminaGauge? StoredStamina => _stamina;

    public StaminaGauge? StoredEventStamina => _eventStamina;

    public UserStatus StatusAt(DateTimeOffset now, IMasterDataProvider masterDataProvider) => new(
        Profile,
        Rank,
        GaugeAt(false, now, masterDataProvider).ToStamina(MaxStaminaOf(false, masterDataProvider)),
        GaugeAt(true, now, masterDataProvider).ToStamina(MaxStaminaOf(true, masterDataProvider)),
        SelectedPartyId,
        StarterPartyId,
        RegisteredAt,
        Extensions);

    public StaminaRecoveryOutcome RecoverStamina(StaminaRecovery recovery, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var gauge = GaugeAt(recovery.IsEvent, now, masterDataProvider);
        var maxQuantity = MaxStaminaOf(recovery.IsEvent, masterDataProvider);
        var staminaType = recovery.IsEvent ? QuestChapterMasterInfo.EventStaminaType : QuestChapterMasterInfo.NormalStaminaType;
        List<Balance> items = [];

        if (recovery.UsesGems)
        {
            var price = masterDataProvider.StaminaGemPriceOf(staminaType, gauge.RecoveryCountByGem + 1);
            if (price <= 0)
            {
                throw new GameException(
                    GameErrorType.StaminaRecoveryInvalid, $"The player has used gems {gauge.RecoveryCountByGem} times today, the most there are prices for.");
            }

            SpendGems(price, "A stamina refill");
            gauge = gauge with
            {
                Quantity = Math.Min(gauge.Quantity + (int)masterDataProvider.DefineValueOf(RecoveryAmountDefine), StaminaCeilingOf(recovery.IsEvent, masterDataProvider)),
                RecoveryCountByGem = gauge.RecoveryCountByGem + 1,
            };
        }
        else
        {
            var item = masterDataProvider.FindStaminaItem(recovery.MasterItemId);
            var mostUsable = item is { Value: > 0 } && gauge.Quantity < maxQuantity ? ((maxQuantity - gauge.Quantity) / item.Value) + 1 : 0;
            if (item is null || item.StaminaType != staminaType || recovery.Quantity <= 0 || recovery.Quantity > mostUsable)
            {
                throw new GameException(
                    GameErrorType.StaminaRecoveryInvalid,
                    $"Item {recovery.MasterItemId} cannot be used {recovery.Quantity} times on stamina {gauge.Quantity} of {maxQuantity}.");
            }

            var spent = new Balance(item.MasterStaminaItemId, recovery.Quantity);
            SpendItems([spent]);
            items.Add(Items.Of(spent.MasterId));
            gauge = gauge with
            {
                Quantity = Math.Min(gauge.Quantity + (item.Value * recovery.Quantity), StaminaCeilingOf(recovery.IsEvent, masterDataProvider)),
                RecoveryCountByItem = gauge.RecoveryCountByItem + recovery.Quantity,
            };
        }

        StoreGauge(recovery.IsEvent, gauge with { LastUpdatedAt = now, LastRecoveredAt = now });

        return new StaminaRecoveryOutcome(StatusAt(now, masterDataProvider), Gems, items);
    }

    private void ChargeStamina(QuestChapterMasterInfo chapter, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (chapter.ConsumeStamina <= 0)
        {
            return;
        }

        var ratio = masterDataProvider.QuestCampaignsOf(chapter.MasterQuestChapterId, chapter.MasterQuestEpisodeId)
            .Where(campaign => campaign.Release.IsOpenAt(now, Region))
            .Select(campaign => campaign.ConsumeStaminaRatio)
            .DefaultIfEmpty(QuestCampaignMasterInfo.FullRatio)
            .Min();
        var cost = chapter.ConsumeStamina * ratio / QuestCampaignMasterInfo.FullRatio;
        if (cost <= 0)
        {
            return;
        }

        var gauge = GaugeAt(chapter.UsesEventStamina, now, masterDataProvider);
        if (gauge.Quantity < cost)
        {
            throw new GameException(
                GameErrorType.StaminaInsufficient, $"Chapter {chapter.MasterQuestChapterId} costs {cost} stamina; the player has {gauge.Quantity}.");
        }

        StoreGauge(chapter.UsesEventStamina, gauge with { Quantity = gauge.Quantity - cost });
    }

    private void RefillStamina(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        foreach (var isEvent in new[] { false, true })
        {
            var gauge = GaugeAt(isEvent, now, masterDataProvider);
            StoreGauge(isEvent, gauge with { Quantity = Math.Max(gauge.Quantity, MaxStaminaOf(isEvent, masterDataProvider)), LastUpdatedAt = now });
        }
    }

    private StaminaGauge GaugeAt(bool isEvent, DateTimeOffset now, IMasterDataProvider masterDataProvider)
    {
        var maxQuantity = MaxStaminaOf(isEvent, masterDataProvider);
        var seconds = masterDataProvider.DefineValueOf(isEvent ? EventRecoveryTimeDefine : RecoveryTimeDefine);

        return ((isEvent ? _eventStamina : _stamina) ?? StaminaGauge.Full(maxQuantity, now))
            .SettledAt(now, maxQuantity, seconds > 0 ? (int)seconds : DefaultStaminaRecoverySeconds, Region);
    }

    private void StoreGauge(bool isEvent, StaminaGauge gauge)
    {
        if (isEvent)
        {
            _eventStamina = gauge;
        }
        else
        {
            _stamina = gauge;
        }
    }

    private int MaxStaminaOf(bool isEvent, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.MaxStaminaOf(Rank.Level, isEvent) is > 0 and var maxQuantity ? maxQuantity : StarterStamina;

    private static int StaminaCeilingOf(bool isEvent, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.DefineValueOf(isEvent ? EventMaxRecoveryCountDefine : MaxRecoveryCountDefine) is > 0 and var ceiling
            ? (int)ceiling
            : int.MaxValue;
}
