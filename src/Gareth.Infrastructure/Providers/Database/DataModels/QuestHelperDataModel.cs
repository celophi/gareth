namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record QuestHelperDataModel
{
    public long Friend { get; init; }

    public int Attribute { get; init; }
}
