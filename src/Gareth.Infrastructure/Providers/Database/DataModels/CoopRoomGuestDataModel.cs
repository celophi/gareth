namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CoopRoomGuestDataModel
{
    public long Number { get; init; }

    public int Seat { get; init; }
}
