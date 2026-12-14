using Gareth.Api.Admin;
using Gareth.Api.ErrorHandling;
using Gareth.Api.Ggl;
using Gareth.Api.Maintenance;
using Gareth.Api.Protocol;
using Gareth.Api.Titles;
using Gareth.Api.Users;
using Gareth.Domain;
using Gareth.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GameExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();

builder.Services.Configure<GameProtocolOptions>(builder.Configuration.GetSection(GameProtocolOptions.Section));
builder.Services.Configure<GglOptions>(builder.Configuration.GetSection(GglOptions.Section));
builder.Services.Configure<MaintenanceOptions>(builder.Configuration.GetSection(MaintenanceOptions.Section));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.Section));

builder.Services
    .AddDomain()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<PathNormalizationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseRouting();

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
app.MapAdminEndpoints();

app.Run();
