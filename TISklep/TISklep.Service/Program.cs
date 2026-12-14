using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using TISklep.Service.Application;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddDbContext<BoardGamesContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

builder.Services.AddHttpClient<IKeycloakAdminService, KeycloakAdminService>();

var authority = builder.Configuration["Keycloak:Authority"] ?? "http://localhost:8080/realms/TI-sklep";
var metadataAddress = builder.Configuration["Keycloak:MetadataAddress"];
var validIssuers = builder.Configuration.GetSection("Keycloak:ValidIssuers").Get<string[]>()
                   ?? [authority];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        if (!string.IsNullOrWhiteSpace(metadataAddress))
        {
            options.MetadataAddress = metadataAddress;
        }

        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = validIssuers,
            ValidateAudience = false,
            ValidateLifetime = true,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    var realmAccess = context.Principal.FindFirst("realm_access")?.Value;
                    if (!string.IsNullOrWhiteSpace(realmAccess))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(realmAccess);
                            if (doc.RootElement.TryGetProperty("roles", out var rolesElement) &&
                                rolesElement.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var role in rolesElement.EnumerateArray())
                                {
                                    var roleName = role.GetString();
                                    if (!string.IsNullOrWhiteSpace(roleName) &&
                                        !identity.HasClaim(ClaimTypes.Role, roleName))
                                    {
                                        identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                                    }
                                }
                            }
                        }
                        catch (JsonException ex)
                        {
                            Log.Warning(ex, "Nie udało się sparsować claimu realm_access z tokenu JWT.");
                        }
                    }
                }

                return Task.CompletedTask;
            }
        };
    });

static bool HasApiScope(AuthorizationHandlerContext context)
{
    var scopeClaim = context.User.FindFirst("scope")?.Value;
    if (string.IsNullOrEmpty(scopeClaim))
    {
        return false;
    }

    var scopes = scopeClaim.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    return scopes.Contains("TI-sklep:api");
}

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ApiScope", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(HasApiScope);
    })
    .AddPolicy("AdminOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Administrator");
        policy.RequireAssertion(HasApiScope);
    });

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:5000", "https://localhost:5002", "http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("GrpcWebCors", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
            {
                if (allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (builder.Environment.IsDevelopment() &&
                    Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                    (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                     uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }

                return false;
            })
            .AllowAnyMethod()
            .AllowAnyHeader()
            .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});

builder.Services.AddGrpc();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseCors("GrpcWebCors");

app.UseAuthentication();
app.UseAuthorization();

app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });

app.MapGrpcService<CatalogGrpcService>()
    .RequireCors("GrpcWebCors");

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BoardGamesContext>();
    try
    {
        dbContext.Database.Migrate();
        Log.Information("Migracje bazy danych zostały nałożone pomyślnie.");
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Błąd podczas nakładania migracji bazy danych.");
    }
}

app.Run();
