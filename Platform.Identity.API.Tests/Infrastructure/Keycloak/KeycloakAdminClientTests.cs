using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Platform.Identity.API.Infrastructure.Keycloak;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Keycloak;

public sealed class KeycloakAdminClientTests
{
    [Fact]
    public async Task AssignRealmRoleAsync_WhenKeycloakCallsSucceed_SendsExpectedRequests()
    {
        var handler = new FakeHttpMessageHandler
        {
            Responses =
            [
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"access_token\":\"token-123\"}", Encoding.UTF8, "application/json")
                },
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"id\":\"role-1\",\"name\":\"admin\"}", Encoding.UTF8, "application/json")
                },
                new HttpResponseMessage(HttpStatusCode.NoContent)
            ]
        };
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://keycloak.local")
        };
        var client = new KeycloakAdminClient(
            httpClient,
            Options.Create(new KeycloakAdminOptions
            {
                BaseUrl = "https://keycloak.local",
                Realm = "platform",
                ClientId = "identity-api",
                ClientSecret = "secret"
            }));

        var userId = Guid.CreateVersion7();
        await client.AssignRealmRoleAsync(userId, "admin", CancellationToken.None);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Contains("/realms/platform/protocol/openid-connect/token", handler.Requests[0].RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Requests[1].Headers.Authorization?.Scheme);
        Assert.Equal("token-123", handler.Requests[1].Headers.Authorization?.Parameter);
        Assert.Contains($"/admin/realms/platform/users/{userId}/role-mappings/realm", handler.Requests[2].RequestUri!.ToString());
    }

    [Fact]
    public async Task AssignRealmRoleAsync_WhenTokenRequestFails_ThrowsMeaningfulError()
    {
        var handler = new FakeHttpMessageHandler
        {
            Responses =
            [
                new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("bad credentials")
                }
            ]
        };
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://keycloak.local")
        };
        var client = new KeycloakAdminClient(
            httpClient,
            Options.Create(new KeycloakAdminOptions
            {
                BaseUrl = "https://keycloak.local",
                Realm = "platform",
                ClientId = "identity-api",
                ClientSecret = "secret"
            }));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.AssignRealmRoleAsync(Guid.CreateVersion7(), "admin", CancellationToken.None));

        Assert.Contains("Failed to get Keycloak admin access token", exception.Message);
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        public List<HttpResponseMessage> Responses { get; init; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(CloneRequest(request));
            if (Responses.Count == 0)
            {
                throw new InvalidOperationException("No fake response configured.");
            }

            var response = Responses[0];
            Responses.RemoveAt(0);
            return Task.FromResult(response);
        }

        private static HttpRequestMessage CloneRequest(HttpRequestMessage request)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri);

            foreach (var header in request.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return clone;
        }
    }
}
