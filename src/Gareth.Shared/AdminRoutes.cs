namespace Gareth.Shared;

public static class AdminRoutes
{
    public const string Prefix = "admin";
    public const string Status = Prefix + "/status";
    public const string Accounts = Prefix + "/accounts";
    public const string Account = Accounts + "/{userId:long}";
    public const string AccountLucre = Account + "/lucre";
    public const string AccountCrystals = Account + "/crystals";
    public const string AccountSpellShards = Account + "/spell-shards";
    public const string AccountLoginDays = Account + "/login-days";
    public const string AccountEventPoints = Account + "/event-points/{masterPointId:long}";
    public const string AccountTraderPoints = Account + "/trader-points/{masterLotteryPointItemId:long}";
    public const string AccountInventoryItem = Account + "/inventory-items/{masterItemId:long}";
    public const string AccountExport = Account + "/export";
    public const string AccountImport = Account + "/import";
    public const string Requests = Prefix + "/requests";
    public const string Imports = Prefix + "/imports";
    public const string Calendar = Prefix + "/calendar";
    public const string CalendarEvent = Prefix + "/calendar/event";
    public const string CalendarHarvest = Prefix + "/calendar/harvest";
    public const string CalendarReplay = Prefix + "/calendar/replay";
    public const string Gifts = Prefix + "/gifts";
    public const string AccountGifts = Account + "/gifts";
    public const string Notices = Prefix + "/notices";
}
