using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TISklep.Service.Application;

public interface IKeycloakAdminService
{
    Task<(bool Success, string Message)> UpdateUserBasicsAsync(
        string keycloakUserId,
        string firstName,
        string lastName,
        string email,
        CancellationToken cancellationToken = default);

    Task<(bool Success, string Message)> ChangePasswordAsync(
        string keycloakUserId,
        string username,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);
}

public class KeycloakAdminService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<KeycloakAdminService> logger) : IKeycloakAdminService
{
    private string BaseUrl => NormalizeBaseUrl(configuration["Keycloak:BaseUrl"]);
    private string Realm => configuration["Keycloak:Realm"] ?? "TI-sklep";
    private string ClientId => configuration["Keycloak:ClientId"] ?? "portal";
    private string AdminUsername => configuration["Keycloak:AdminUsername"] ?? "admin";
    private string AdminPassword => configuration["Keycloak:AdminPassword"] ?? "admin";

    private static string NormalizeBaseUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "http://localhost:8080";
        }

        var trimmed = raw.Trim().TrimEnd('/');
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        return trimmed.Contains('.') ? $"https://{trimmed}" : $"https://{trimmed}.onrender.com";
    }

    public async Task<(bool Success, string Message)> UpdateUserBasicsAsync(
        string keycloakUserId,
        string firstName,
        string lastName,
        string email,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var adminToken = await GetAdminAccessTokenAsync(cancellationToken);
            if (string.IsNullOrEmpty(adminToken))
            {
                return (false, "Nie udało się połączyć z usługą administracyjną Keycloak.");
            }

            var userUrl = $"{BaseUrl}/admin/realms/{Realm}/users/{Uri.EscapeDataString(keycloakUserId)}";

            using var getRequest = new HttpRequestMessage(HttpMethod.Get, userUrl);
            getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            using var getResponse = await httpClient.SendAsync(getRequest, cancellationToken);
            if (!getResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Nie udało się pobrać profilu użytkownika {KeycloakId} z Keycloak: {Status}",
                    keycloakUserId, getResponse.StatusCode);
                return (false, "Nie udało się odczytać konta użytkownika w Keycloak.");
            }

            var rawJson = await getResponse.Content.ReadAsStringAsync(cancellationToken);
            var userNode = JsonNode.Parse(rawJson)?.AsObject() ?? new JsonObject();

            userNode["firstName"] = firstName;
            userNode["lastName"] = lastName;
            if (!string.IsNullOrWhiteSpace(email))
            {
                userNode["email"] = email;
            }

            using var putRequest = new HttpRequestMessage(HttpMethod.Put, userUrl)
            {
                Content = new StringContent(userNode.ToJsonString(), Encoding.UTF8, "application/json")
            };
            putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            using var putResponse = await httpClient.SendAsync(putRequest, cancellationToken);
            if (putResponse.StatusCode == HttpStatusCode.Conflict)
            {
                return (false, "Podany adres e-mail jest już przypisany do innego konta.");
            }

            if (!putResponse.IsSuccessStatusCode)
            {
                var errorBody = await putResponse.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Błąd aktualizacji użytkownika {KeycloakId} w Keycloak ({Status}): {Body}",
                    keycloakUserId, putResponse.StatusCode, errorBody);
                return (false, "Keycloak odrzucił aktualizację danych konta.");
            }

            return (true, "Dane konta zostały zsynchronizowane z Keycloak.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Wyjątek podczas aktualizacji profilu w Keycloak dla {KeycloakId}.", keycloakUserId);
            return (false, "Błąd połączenia z serwerem uwierzytelniania Keycloak.");
        }
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(
        string keycloakUserId,
        string username,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currentPassword))
        {
            return (false, "Podaj aktualne hasło.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            return (false, "Nowe hasło musi mieć co najmniej 6 znaków.");
        }

        try
        {
            var isCurrentValid = await VerifyUserPasswordAsync(username, currentPassword, cancellationToken);
            if (!isCurrentValid)
            {
                return (false, "Podane aktualne hasło jest nieprawidłowe.");
            }

            var adminToken = await GetAdminAccessTokenAsync(cancellationToken);
            if (string.IsNullOrEmpty(adminToken))
            {
                return (false, "Nie udało się uzyskać autoryzacji administracyjnej w Keycloak.");
            }

            var resetUrl = $"{BaseUrl}/admin/realms/{Realm}/users/{Uri.EscapeDataString(keycloakUserId)}/reset-password";
            var payload = JsonSerializer.Serialize(new
            {
                type = "password",
                value = newPassword,
                temporary = false
            });

            using var resetRequest = new HttpRequestMessage(HttpMethod.Put, resetUrl)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            resetRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            using var resetResponse = await httpClient.SendAsync(resetRequest, cancellationToken);
            if (!resetResponse.IsSuccessStatusCode)
            {
                var errorBody = await resetResponse.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Keycloak odrzucił zmianę hasła dla {Username} ({Status}): {Body}",
                    username, resetResponse.StatusCode, errorBody);
                return (false, "Keycloak odrzucił nowe hasło (sprawdź wymagania polityki haseł).");
            }

            return (true, "Hasło zostało pomyślnie zmienione.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Wyjątek podczas zmiany hasła w Keycloak dla {Username}.", username);
            return (false, "Błąd połączenia z serwerem uwierzytelniania Keycloak.");
        }
    }

    private async Task<bool> VerifyUserPasswordAsync(
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        var tokenUrl = $"{BaseUrl}/realms/{Realm}/protocol/openid-connect/token";
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = ClientId,
            ["username"] = username,
            ["password"] = password
        });

        using var response = await httpClient.PostAsync(tokenUrl, content, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    private async Task<string?> GetAdminAccessTokenAsync(CancellationToken cancellationToken)
    {
        var tokenUrl = $"{BaseUrl}/realms/master/protocol/openid-connect/token";
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = AdminUsername,
            ["password"] = AdminPassword
        });

        using var response = await httpClient.PostAsync(tokenUrl, content, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Nie udało się pobrać tokenu admin-cli z Keycloak (Status: {Status}).", response.StatusCode);
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("access_token", out var tokenProp)
            ? tokenProp.GetString()
            : null;
    }
}
