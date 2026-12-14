using TISklep.Client.Endpoints;
using TISklep.Client.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".TISklep.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSession();

app.MapGet("/api/config", (IConfiguration configuration) =>
{
    var grpcUrl = configuration["Frontend:GrpcServiceUrl"] ?? "http://localhost:5051";
    var kcUrl = configuration["Frontend:Keycloak:Url"] ?? "http://localhost:8080";
    var kcRealm = configuration["Frontend:Keycloak:Realm"] ?? "TI-sklep";
    var kcClientId = configuration["Frontend:Keycloak:ClientId"] ?? "portal";

    return Results.Ok(new FrontendConfigResponse(
        grpcUrl,
        new KeycloakFrontendConfig(kcUrl, kcRealm, kcClientId)));
});

app.MapCartEndpoints();

app.Map("/api/{**slug}", () => Results.NotFound(new { message = "Nie znaleziono endpointu API." }));

app.MapFallbackToFile("index.html");

app.Run();
