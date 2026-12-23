using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Application.Identity;

namespace Shared.Infrastructure.Identity;

public class KeycloakIdentityProviderService(
    HttpClient httpClient,
    IOptions<KeycloakAdminOptions> options,
    ILogger<KeycloakIdentityProviderService>? logger = null)
    : IIdentityProviderProvisioningService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string> CreateUserAsync(
        string email,
        string firstName,
        string lastName,
        IEnumerable<string> roles,
        IDictionary<string, string> attributes,
        CancellationToken ct = default)
    {
        var settings = options.Value;
        var accessToken = await GetAdminAccessTokenAsync(settings, ct);
        var userId = await CreateKeycloakUserAsync(
            settings, accessToken, email, firstName, lastName, attributes, ["UPDATE_PASSWORD"], ct);
        await AssignRealmRolesAsync(settings, accessToken, userId, roles, ct);

        return userId;
    }

    public async Task<string> FindOrCreateInviteeAsync(
        string email,
        string firstName,
        string lastName,
        CancellationToken ct = default)
    {
        var settings = options.Value;
        var accessToken = await GetAdminAccessTokenAsync(settings, ct);

        var existing = await FindUserByEmailAsync(settings, accessToken, email, ct);
        if (existing is not null)
            return existing;

        try
        {
            return await CreateKeycloakUserAsync(
                settings,
                accessToken,
                email,
                firstName,
                lastName,
                new Dictionary<string, string>(),
                ["VERIFY_EMAIL", "UPDATE_PASSWORD"],
                ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            // A concurrent invite may have created the account between the lookup and create calls.
            return await FindUserByEmailAsync(settings, accessToken, email, ct)
                ?? throw new InvalidOperationException("Keycloak rechazó la creación del usuario invitado.", ex);
        }
    }

    public async Task SendActivationEmailAsync(
        string identityProviderUserId,
        string redirectUri,
        CancellationToken ct = default)
    {
        var settings = options.Value;
        var accessToken = await GetAdminAccessTokenAsync(settings, ct);
        var url = $"{settings.BaseUrl.TrimEnd('/')}/admin/realms/{settings.Realm}/users/{identityProviderUserId}/execute-actions-email";
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(settings.InvitationClientId))
            query.Add($"client_id={Uri.EscapeDataString(settings.InvitationClientId)}");
        if (!string.IsNullOrWhiteSpace(redirectUri))
            query.Add($"redirect_uri={Uri.EscapeDataString(redirectUri)}");
        if (query.Count > 0)
            url += $"?{string.Join('&', query)}";

        using var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = JsonContent.Create(new[] { "VERIFY_EMAIL", "UPDATE_PASSWORD" }, options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    private async Task<string?> FindUserByEmailAsync(
        KeycloakAdminOptions settings,
        string accessToken,
        string email,
        CancellationToken ct)
    {
        var url = $"{settings.BaseUrl.TrimEnd('/')}/admin/realms/{settings.Realm}/users" +
                  $"?email={Uri.EscapeDataString(email)}&exact=true&briefRepresentation=true";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var users = await response.Content.ReadFromJsonAsync<List<KeycloakUserRepresentation>>(JsonOptions, ct);
        return users?.FirstOrDefault()?.Id;
    }

    private async Task<string> GetAdminAccessTokenAsync(KeycloakAdminOptions settings, CancellationToken ct)
    {
        var tokenUrl = $"{settings.BaseUrl.TrimEnd('/')}/realms/{settings.Realm}/protocol/openid-connect/token";
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret
        };

        using var response = await httpClient.PostAsync(tokenUrl, new FormUrlEncodedContent(form), ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            logger?.LogError(
                "Keycloak admin token request failed for client {ClientId} in realm {Realm} with status {StatusCode}: {ErrorBody}",
                settings.ClientId,
                settings.Realm,
                (int)response.StatusCode,
                errorBody);
        }
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<KeycloakTokenResponse>(JsonOptions, ct);
        if (token is null || string.IsNullOrEmpty(token.AccessToken))
            throw new InvalidOperationException("No se pudo obtener un token de acceso de Keycloak.");

        return token.AccessToken;
    }

    private async Task<string> CreateKeycloakUserAsync(
        KeycloakAdminOptions settings,
        string accessToken,
        string email,
        string firstName,
        string lastName,
        IDictionary<string, string> attributes,
        IEnumerable<string> requiredActions,
        CancellationToken ct)
    {
        var createUserUrl = $"{settings.BaseUrl.TrimEnd('/')}/admin/realms/{settings.Realm}/users";

        var body = new
        {
            username = email,
            email,
            firstName,
            lastName,
            enabled = true,
            emailVerified = false,
            requiredActions,
            attributes = attributes.ToDictionary(a => a.Key, a => new[] { a.Value })
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, createUserUrl)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var location = response.Headers.Location
            ?? throw new InvalidOperationException("Keycloak no devolvió la ubicación del usuario creado.");

        return location.Segments[^1].TrimEnd('/');
    }

    private async Task AssignRealmRolesAsync(
        KeycloakAdminOptions settings,
        string accessToken,
        string userId,
        IEnumerable<string> roles,
        CancellationToken ct)
    {
        var roleList = roles.ToList();
        if (roleList.Count == 0)
            return;

        var roleRepresentations = new List<KeycloakRoleRepresentation>();
        foreach (var roleName in roleList)
        {
            var roleUrl = $"{settings.BaseUrl.TrimEnd('/')}/admin/realms/{settings.Realm}/roles/{roleName}";
            using var roleRequest = new HttpRequestMessage(HttpMethod.Get, roleUrl);
            roleRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var roleResponse = await httpClient.SendAsync(roleRequest, ct);
            roleResponse.EnsureSuccessStatusCode();

            var role = await roleResponse.Content.ReadFromJsonAsync<KeycloakRoleRepresentation>(JsonOptions, ct);
            if (role is not null)
                roleRepresentations.Add(role);
        }

        var assignUrl = $"{settings.BaseUrl.TrimEnd('/')}/admin/realms/{settings.Realm}/users/{userId}/role-mappings/realm";
        using var assignRequest = new HttpRequestMessage(HttpMethod.Post, assignUrl)
        {
            Content = JsonContent.Create(roleRepresentations, options: JsonOptions)
        };
        assignRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var assignResponse = await httpClient.SendAsync(assignRequest, ct);
        assignResponse.EnsureSuccessStatusCode();
    }

    private record KeycloakTokenResponse([property: JsonPropertyName("access_token")] string AccessToken);

    private record KeycloakRoleRepresentation(string Id, string Name);

    private record KeycloakUserRepresentation(string Id);
}
