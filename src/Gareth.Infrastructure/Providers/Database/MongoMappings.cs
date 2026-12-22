using Gareth.Infrastructure.Providers.Database.DataModels;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;

namespace Gareth.Infrastructure.Providers.Database;

internal static class MongoMappings
{
    public const string ConventionName = "Gareth data models";

    static MongoMappings()
    {
        var conventions = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreExtraElementsConvention(true),
        };
        ConventionRegistry.Register(
            ConventionName,
            conventions,
            type => type.Namespace == typeof(AccountDataModel).Namespace);

        BsonClassMap.TryRegisterClassMap<AccountDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(account => account.Number);
        });

        BsonClassMap.TryRegisterClassMap<PlayerDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(player => player.Number);
        });

        BsonClassMap.TryRegisterClassMap<CounterDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(counter => counter.Id);
        });

        BsonClassMap.TryRegisterClassMap<DataTransferDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(transfer => transfer.Number);
        });

        BsonClassMap.TryRegisterClassMap<FriendshipDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(friendship => friendship.Id);
        });

        BsonClassMap.TryRegisterClassMap<CalendarDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(calendar => calendar.Id);
        });
    }

    public static void EnsureRegistered()
    {
    }
}
