using System.Text.Json;
using BasyxDataService.Interfaces;
using BasyxDataService.Models;
using Microsoft.Extensions.Options;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Default implementation of <see cref="IKeycloakTokenService"/> that uses
    /// the resource owner password credentials grant to obtain an access token
    /// from a configured Keycloak token endpoint.
    /// </summary>
    /// <param name="httpClientFactory">
    /// Factory used to create <see cref="HttpClient"/> instances for outgoing requests.
    /// </param>
    /// <param name="opt">
    /// Strongly typed Keycloak options containing token endpoint, client and user credentials.
    /// </param>
    public sealed class KeycloakTokenService(IHttpClientFactory httpClientFactory,IOptions<KeycloakOptions> opt) : IKeycloakTokenService
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly KeycloakOptions _cfg = opt.Value;

        /// <inheritdoc />
        public async Task<string> GetAccessTokenAsync(CancellationToken ct = default)
        {
            using var http = _httpClientFactory.CreateClient();
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = _cfg.ClientId,
                ["username"] = _cfg.Username,
                ["password"] = _cfg.Password
                // For confidential clients, you may additionally send:
                // ["client_secret"] = _cfg.ClientSecret
            });

            var resp = await http.PostAsync(_cfg.TokenEndpoint, form, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            resp.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("access_token").GetString()!;
        }
    }
}
