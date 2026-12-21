using Gareth.Components;
using Gareth.Services;
using Gareth.Shared;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddOptions<ApiOptions>().BindConfiguration(ApiOptions.Section).ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ApiOptions>, ApiOptionsValidator>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpClient<IGarethApiClient, GarethApiClient>((provider, client) =>
{
    var api = provider.GetRequiredService<IOptions<ApiOptions>>().Value;
    client.BaseAddress = new Uri(api.BaseUrl);
    client.DefaultRequestHeaders.Add(AdminHeaders.ApiKey, api.AdminKey);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
