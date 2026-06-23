using Microsoft.Extensions.Options;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Infrastructure.Keycloak.Constants;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Platform.Identity.API.Infrastructure.Keycloak;

/// <summary>
/// Client mỏng để gọi Keycloak Admin API.
/// </summary>
public sealed class KeycloakAdminClient : IKeycloakAdminClient
{
    private readonly HttpClient _httpClient;
    private readonly KeycloakAdminOptions _options;

    public KeycloakAdminClient(HttpClient httpClient, IOptions<KeycloakAdminOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    /// <summary>
    /// Gán một realm role cho user trên Keycloak.
    /// </summary>
    public async Task AssignRealmRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/admin/realms/{_options.Realm}/roles/{Uri.EscapeDataString(roleName)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var roleResponse = await _httpClient.SendAsync(request, cancellationToken);
        if (!roleResponse.IsSuccessStatusCode)
        {
            var error = await roleResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to load role '{roleName}' from Keycloak. Status: {(int)roleResponse.StatusCode}. Response: {error}");
        }

        using var roleDocument = JsonDocument.Parse(await roleResponse.Content.ReadAsStringAsync(cancellationToken));
        var roleRepresentation = new[]
        {
            new KeycloakRoleRepresentation(
                roleDocument.RootElement.GetProperty(KeycloakAdminConstants.RoleIdPropertyName).GetString() ?? string.Empty,
                roleDocument.RootElement.GetProperty(KeycloakAdminConstants.RoleNamePropertyName).GetString() ?? roleName)
        };

        using var assignRequest = new HttpRequestMessage(HttpMethod.Post, $"/admin/realms/{_options.Realm}/users/{userId}/role-mappings/realm")
        {
            Content = JsonContent.Create(roleRepresentation)
        };
        assignRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var assignResponse = await _httpClient.SendAsync(assignRequest, cancellationToken);
        if (!assignResponse.IsSuccessStatusCode)
        {
            var error = await assignResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to assign role '{roleName}' to user '{userId}'. Status: {(int)assignResponse.StatusCode}. Response: {error}");
        }
    }

    /// <summary>
    /// Gán một attribute tùy chỉnh cho user trên Keycloak mà không làm mất các attribute khác.
    /// </summary>
    public async Task SetUserAttributeAsync(Guid userId, string attributeName, string value, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/admin/realms/{_options.Realm}/users/{userId}");
        getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var getResponse = await _httpClient.SendAsync(getRequest, cancellationToken);
        if (!getResponse.IsSuccessStatusCode)
        {
            var error = await getResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to load user profile '{userId}' from Keycloak. Status: {(int)getResponse.StatusCode}. Response: {error}");
        }

        var jsonString = await getResponse.Content.ReadAsStringAsync(cancellationToken);
        var userNode = System.Text.Json.Nodes.JsonNode.Parse(jsonString);
        if (userNode is null)
            throw new InvalidOperationException($"Failed to parse Keycloak user profile JSON for user '{userId}'.");

        var attributesNode = userNode["attributes"];
        if (attributesNode is null)
        {
            userNode["attributes"] = new System.Text.Json.Nodes.JsonObject();
            attributesNode = userNode["attributes"];
        }

        var arrayNode = new System.Text.Json.Nodes.JsonArray(System.Text.Json.Nodes.JsonValue.Create(value));
        attributesNode![attributeName] = arrayNode;

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, $"/admin/realms/{_options.Realm}/users/{userId}")
        {
            Content = new StringContent(userNode.ToJsonString(), System.Text.Encoding.UTF8, "application/json")
        };
        putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var putResponse = await _httpClient.SendAsync(putRequest, cancellationToken);
        if (!putResponse.IsSuccessStatusCode)
        {
            var error = await putResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to update user profile '{userId}' on Keycloak. Status: {(int)putResponse.StatusCode}. Response: {error}");
        }
    }

    /// <summary>
    /// Lấy danh sách các realm role đã gán cho user trên Keycloak.
    /// </summary>
    public async Task<List<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/admin/realms/{_options.Realm}/users/{userId}/role-mappings/realm/composite");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to load role mappings for user '{userId}' from Keycloak. Status: {(int)response.StatusCode}. Response: {error}");
        }

        var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(jsonString);
        
        var roles = new List<string>();
        foreach (var element in document.RootElement.EnumerateArray())
        {
            if (element.TryGetProperty(KeycloakAdminConstants.RoleNamePropertyName, out var nameProp))
            {
                var roleName = nameProp.GetString();
                if (!string.IsNullOrWhiteSpace(roleName))
                {
                    if (roleName != "default-roles-platform" && 
                        roleName != "offline_access" && 
                        roleName != "uma_authorization")
                    {
                        roles.Add(roleName);
                    }
                }
            }
        }

        return roles;
    }

    /// <summary>
    /// Lấy access token cho confidential client của service này.
    /// </summary>
    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/realms/{_options.Realm}/protocol/openid-connect/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                [KeycloakAdminConstants.GrantTypeFieldName] = KeycloakAdminConstants.ClientCredentialsGrantType,
                [KeycloakAdminConstants.ClientIdFieldName] = _options.ClientId,
                [KeycloakAdminConstants.ClientSecretFieldName] = _options.ClientSecret
            })
        };

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to get Keycloak admin access token. Status: {(int)response.StatusCode}. Response: {error}");
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty(KeycloakAdminConstants.AccessTokenPropertyName).GetString()
            ?? throw new InvalidOperationException("Keycloak admin access token was not returned.");
    }

    private sealed record KeycloakRoleRepresentation(string Id, string Name);
}
