using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public StaminaGauge? StoredStamina => _staminaBars.Normal;

    public StaminaGauge? StoredEventStamina => _staminaBars.Event;

    public UserStatus StatusAt(DateTimeOffset now, IMasterDataProvider masterDataProvider) => new(
        Profile,
        Rank,
        _staminaBars.StatusOf(false, Rank.Level, Region, masterDataProvider, now),
        _staminaBars.StatusOf(true, Rank.Level, Region, masterDataProvider, now),
        SelectedPartyId,
        SelectedMultiPartyId,
        RegisteredAt,
        Extensions);

    public StaminaRecoveryOutcome RecoverStamina(StaminaRecovery recovery, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<Balance> items = [];

        if (recovery.UsesGems)
        {
            _wallet.SpendGems(
                _staminaBars.GemPriceOfNextRefill(recovery.IsEvent, Rank.Level, Region, masterDataProvider, now),
                "A stamina refill",
                "A stamina refill",
                now);
            _staminaBars.RefillWithGems(recovery.IsEvent, Rank.Level, Region, masterDataProvider, now);
        }
        else
        {
            var item = _staminaBars.ItemForRefill(recovery, Rank.Level, Region, masterDataProvider, now);
            _wallet.SpendItems([new Balance(item.MasterStaminaItemId, recovery.Quantity)]);
            items.Add(Items.Of(item.MasterStaminaItemId));
            _staminaBars.RefillWithItems(recovery, item, Rank.Level, Region, masterDataProvider, now);
        }

        return new StaminaRecoveryOutcome(StatusAt(now, masterDataProvider), Gems, items);
    }

    private void ChargeStamina(QuestChapterMasterInfo chapter, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        _staminaBars.Charge(chapter, Rank.Level, Region, masterDataProvider, now);

    private void RefillStamina(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        _staminaBars.Refill(Rank.Level, Region, masterDataProvider, now);
}
