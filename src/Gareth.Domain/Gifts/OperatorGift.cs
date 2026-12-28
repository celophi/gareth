using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public sealed record OperatorGift(RewardType RewardType, long ItemId, int Count, long MasterReasonId)
{
    public void EnsureCanBeSent(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var choice = GiftChoices.At(masterDataProvider, now).FirstOrDefault(choice => choice.RewardType == RewardType && choice.ItemId == ItemId)
            ?? throw new GameException(GameErrorType.GiftNotOffered);

        if (Count < 1 || Count > choice.MostAtOnce)
        {
            throw new GameException(GameErrorType.GiftCountInvalid, $"Send from 1 to {choice.MostAtOnce} of this at once.");
        }

        if (!GiftReasons.OfOperator.Contains(MasterReasonId))
        {
            throw new GameException(GameErrorType.GiftReasonInvalid);
        }
    }
}
