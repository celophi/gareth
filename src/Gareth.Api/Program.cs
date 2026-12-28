using Gareth.Api.Admin;
using Gareth.Api.Cdn;
using Gareth.Api.Characters;
using Gareth.Api.Equipments;
using Gareth.Api.Abysses;
using Gareth.Api.Coop;
using Gareth.Api.Friends;
using Gareth.Api.ErrorHandling;
using Gareth.Api.Ggl;
using Gareth.Api.Migrations;
using Gareth.Api.Home;
using Gareth.Api.Invites;
using Gareth.Api.Items;
using Gareth.Api.Limits;
using Gareth.Api.LoginBonuses;
using Gareth.Api.Lotteries;
using Gareth.Api.Gifts;
using Gareth.Api.Shops;
using Gareth.Api.Staminas;
using Gareth.Api.Maintenance;
using Gareth.Api.MemoryGems;
using Gareth.Api.Missions;
using Gareth.Api.Parties;
using Gareth.Api.Protocol;
using Gareth.Api.Proxies;
using Gareth.Api.Quests;
using Gareth.Api.Rankings;
using Gareth.Api.Titles;
using Gareth.Api.Tutorials;
using Gareth.Api.Users;
using Gareth.Api.Web;
using Gareth.Application;
using Gareth.Infrastructure;
using Gareth.Infrastructure.Settings;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddRazorComponents();

builder.Services.AddSingleton<PlayerTurns>();
builder.Services.AddSingleton<GameJsonSerializer>();
builder.Services.AddScoped<RequestCalendar>();

builder.Services.AddSingleton<IConfigureOptions<ForwardedHeadersOptions>, ConfigureForwardedHeaders>();

builder.Services.AddRequestLimits();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GameExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
});

builder.Services
    .AddSettings<GameProtocolOptions, GameProtocolOptionsValidator>(GameProtocolOptions.Section)
    .AddSettings<GglOptions, GglOptionsValidator>(GglOptions.Section)
    .AddSettings<MaintenanceOptions, MaintenanceOptionsValidator>(MaintenanceOptions.Section)
    .AddSettings<AdminOptions>(AdminOptions.Section)
    .AddSettings<ProxyOptions, ProxyOptionsValidator>(ProxyOptions.Section)
    .AddSettings<LimitsOptions, LimitsOptionsValidator>(LimitsOptions.Section)
    .AddSettings<GameplayOptions>(GameplayOptions.Section)
    .AddSettings<CoopOptions, CoopOptionsValidator>(CoopOptions.Section);

builder.Services
    .AddApplication()
    .AddInfrastructure();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<PathNormalizationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<GameSignatureMiddleware>();
app.UseMiddleware<PlayerTurnMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapMaintenanceEndpoints();
app.MapGglAuthEndpoints();
app.MapGglModerationEndpoints();
app.MapGglPaymentEndpoints();
app.MapGglMigrationEndpoints();
app.MapUserEndpoints();
app.MapMigrationEndpoints();
app.MapTitleEndpoints();
app.MapTutorialEndpoints();
app.MapQuestEndpoints();
app.MapCoopEndpoints();
app.MapStaminaEndpoints();
app.MapPartyEndpoints();
app.MapFriendEndpoints();
app.MapInviteEndpoints();
app.MapAbyssEndpoints();
app.MapRankingEndpoints();
app.MapCharacterEndpoints();
app.MapEquipmentEndpoints();
app.MapMemoryGemEndpoints();
app.MapItemEndpoints();
app.MapLotteryEndpoints();
app.MapShopEndpoints();
app.MapGiftEndpoints();
app.MapMissionEndpoints();
app.MapLoginBonusEndpoints();
app.MapHomeEndpoints();
app.MapWebEndpoints();
app.MapCdnEndpoints();
app.MapAdminEndpoints();

app.Services.GetService<IStartupValidator>()?.Validate();
app.Run();
