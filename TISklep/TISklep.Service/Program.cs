using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Serilog;
using TISklep.Service.Application;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

var rawConnectionString = !string.IsNullOrWhiteSpace(builder.Configuration["DATABASE_URL"])
    ? builder.Configuration["DATABASE_URL"]
    : builder.Configuration.GetConnectionString("PostgresConnection");
var postgresConnection = NormalizePostgresConnectionString(rawConnectionString);

builder.Services.AddDbContext<BoardGamesContext>(options =>
    options.UseNpgsql(postgresConnection));

builder.Services.AddHttpClient<IKeycloakAdminService, KeycloakAdminService>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var realm = builder.Configuration["Keycloak:Realm"] ?? "TI-sklep";
var keycloakBaseUrl = NormalizePublicUrl(builder.Configuration["Keycloak:BaseUrl"], "http://localhost:8080");
var configuredAuthority = builder.Configuration["Keycloak:Authority"];
var authority = !string.IsNullOrWhiteSpace(configuredAuthority)
    ? NormalizePublicUrl(configuredAuthority, $"{keycloakBaseUrl}/realms/{realm}")
    : $"{keycloakBaseUrl}/realms/{realm}";

var metadataAddress = builder.Configuration["Keycloak:MetadataAddress"];
var configuredIssuers = builder.Configuration.GetSection("Keycloak:ValidIssuers").Get<string[]>() ?? [];
var validIssuers = configuredIssuers
    .Select(i => NormalizePublicUrl(i, string.Empty))
    .Where(i => !string.IsNullOrWhiteSpace(i))
    .Append(authority)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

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

var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                        ?? ["http://localhost:5000", "https://localhost:5002", "http://localhost:5173"];
var allowedOrigins = configuredOrigins
    .Select(o => NormalizePublicUrl(o, string.Empty))
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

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

app.UseForwardedHeaders();
app.UseSerilogRequestLogging();

app.UseCors("GrpcWebCors");

app.UseAuthentication();
app.UseAuthorization();

app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGrpcService<CatalogGrpcService>()
    .RequireCors("GrpcWebCors");

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BoardGamesContext>();
    for (var attempt = 1; attempt <= 3; attempt++)
    {
        try
        {
            dbContext.Database.Migrate();
            Log.Information("Migracje bazy danych zostały nałożone pomyślnie.");
            break;
        }
        catch (Exception ex) when (attempt < 3)
        {
            Log.Warning(ex, "Próba {Attempt}/3 nałożenia migracji bazy danych nie powiodła się. Ponawiam...", attempt);
            Thread.Sleep(2000);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Błąd podczas nakładania migracji bazy danych.");
        }
    }
}

app.Run();

static string NormalizePublicUrl(string? raw, string fallback)
{
    if (string.IsNullOrWhiteSpace(raw))
    {
        return fallback.TrimEnd('/');
    }

    var trimmed = raw.Trim().TrimEnd('/');
    if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
    {
        return trimmed;
    }

    // Obsługa nazw usług z Render Blueprint (fromService property: host)
    return trimmed.Contains('.') ? $"https://{trimmed}" : $"https://{trimmed}.onrender.com";
}

static string NormalizePostgresConnectionString(string? raw)
{
    if (string.IsNullOrWhiteSpace(raw))
    {
        return "Host=localhost;Port=5432;Database=tisklep_db;Username=tisklep_user;Password=tisklep_password";
    }

    var trimmed = raw.Trim();
    if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return trimmed;
    }

    var uri = new Uri(trimmed);
    var userInfo = uri.UserInfo.Split(':', 2);
    var csb = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
        SslMode = SslMode.Prefer
    };

    return csb.ConnectionString;
}
