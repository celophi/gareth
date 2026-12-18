using Gareth.Api.Admin;
using Gareth.Api.Cdn;
using Gareth.Api.Characters;
using Gareth.Api.Equipments;
using Gareth.Api.ErrorHandling;
using Gareth.Api.Ggl;
using Gareth.Api.Home;
using Gareth.Api.Items;
using Gareth.Api.LoginBonuses;
using Gareth.Api.Lotteries;
using Gareth.Api.Maintenance;
using Gareth.Api.Missions;
using Gareth.Api.Parties;
using Gareth.Api.Protocol;
using Gareth.Api.Quests;
using Gareth.Api.Titles;
using Gareth.Api.Tutorial;
using Gareth.Api.Users;
using Gareth.Api.Web;
using Gareth.Application;
using Gareth.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddSingleton<PlayerTurns>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GameExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();

builder.Services.Configure<GameProtocolOptions>(builder.Configuration.GetSection(GameProtocolOptions.Section));
builder.Services.Configure<GglOptions>(builder.Configuration.GetSection(GglOptions.Section));
builder.Services.Configure<MaintenanceOptions>(builder.Configuration.GetSection(MaintenanceOptions.Section));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.Section));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<PathNormalizationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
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
app.MapUserEndpoints();
app.MapTitleEndpoints();
app.MapTutorialEndpoints();
app.MapQuestEndpoints();
app.MapPartyEndpoints();
app.MapCharacterEndpoints();
app.MapEquipmentEndpoints();
app.MapItemEndpoints();
app.MapLotteryEndpoints();
app.MapMissionEndpoints();
app.MapLoginBonusEndpoints();
app.MapHomeEndpoints();
app.MapWebEndpoints();
app.MapCdnEndpoints(builder.Configuration, builder.Environment.ContentRootPath);
app.MapAdminEndpoints();

app.Run();
