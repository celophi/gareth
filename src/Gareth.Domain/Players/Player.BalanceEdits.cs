using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int NameLimit = 9;

    public string? AccountName => string.IsNullOrWhiteSpace(Profile.Name) ? null : Profile.Name;

    public bool EditName(string? expectedName, string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length is 0 or > NameLimit || name.Any(char.IsControl))
        {
            throw new GameException(GameErrorType.PlayerNameInvalid);
        }

        if (AccountName != expectedName)
        {
            throw new GameException(GameErrorType.AccountBalanceChanged);
        }

        if (Profile.Name == trimmed)
        {
            return false;
        }

        UpdateProfile(trimmed, null, null, null);
        return true;
    }

    public bool EditStamina(bool isEvent, BalanceEdit edit, IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        _staminaBars.Edit(isEvent, edit, Rank.Level, Region, masterDataProvider, now);

    public bool EditLucre(BalanceEdit edit) => _wallet.EditLucre(edit);

    public bool EditSpellShards(BalanceEdit edit) => _wallet.EditSpellShards(edit);

    public bool EditFreeCrystals(BalanceEdit edit) => _wallet.EditGems(edit);

    public bool EditTraderPoints(long masterLotteryPointItemId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var pointItem = masterDataProvider.LotteryPointItems.FirstOrDefault(item => item.MasterLotteryPointItemId == masterLotteryPointItemId)
            ?? throw new GameException(GameErrorType.TraderPointItemNotFound);

        return _wallet.EditItem(masterLotteryPointItemId, edit, pointItem.MaxLimit, GameErrorType.TraderPointBalanceInvalid);
    }

    public bool EditEventPoints(long masterPointId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        if (!masterDataProvider.EventPoints.Any(point => point.MasterPointId == masterPointId))
        {
            throw new GameException(GameErrorType.EventPointNotFound);
        }

        return _wallet.EditEventPoint(masterPointId, edit);
    }

    public bool EditInventoryItem(long masterItemId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var inventoryItem = masterDataProvider.InventoryItems.FirstOrDefault(item => item.MasterItemId == masterItemId)
            ?? throw new GameException(GameErrorType.InventoryItemNotFound);

        return _wallet.EditItem(masterItemId, edit, inventoryItem.MaxLimit, GameErrorType.InventoryItemBalanceInvalid);
    }
}
