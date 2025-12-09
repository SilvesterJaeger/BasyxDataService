using BasyxDataService.Models;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BasyxDataService.Interfaces;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Default HTTP-based implementation of <see cref="IAasClient"/> that communicates
    /// with an AAS repository (e.g. BaSyx AAS Environment) using a configured base URL
    /// and Keycloak-based authentication.
    /// </summary>
    public sealed class AasClient(HttpClient http, IOptions<AasRepoSettings> opt, IKeycloakTokenService tokens): IAasClient
    {
        /// <summary>
        /// Normalized base URL of the AAS repository (trailing slash removed).
        /// </summary>
        private readonly string _base = opt.Value.BaseUrl.TrimEnd('/');

        /// <inheritdoc />
        public async Task<string> GetSubmodelRawAsync(string identifierOrEncoded, bool alreadyEncoded = false, CancellationToken ct = default)
        {
            var idPath = alreadyEncoded ? identifierOrEncoded : Base64UrlEncode(identifierOrEncoded);
            var url = $"{_base}/submodels/{idPath}";

            var token = await tokens.GetAccessTokenAsync(ct);

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            req.Headers.Accept.ParseAdd("application/json");

            using var res = await http.SendAsync(req, ct);
            res.EnsureSuccessStatusCode();

            return await res.Content.ReadAsStringAsync(ct);
        }

        /// <inheritdoc />
        public async Task<string?> GetPropertyStringAsync(string submodelId,string idShortPath,string bearerToken,CancellationToken ct = default)
        {
            string smEnc = ToBase64Url(submodelId);

            // accept both "a/b" and "a.b" and normalize to a dot path
            string dotPath = string.Join('.',
                idShortPath
                    .Replace('\\', '/')            // just in case
                    .Replace('.', '/')             // normalize separators
                    .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(Uri.EscapeDataString));

            var url = $"{_base}/submodels/{smEnc}/submodel-elements/{dotPath}";

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
            req.Headers.Accept.ParseAdd("application/json");

            using var resp = await http.SendAsync(req, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                return null;

            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync(ct);
        }

        /// <inheritdoc />
        public async Task<double?> GetPropertyDoubleAsync(string submodelId,string idShortPath,string bearerToken,CancellationToken ct = default)
        {
            string smEnc = ToBase64Url(submodelId);

            string dotPath = string.Join('.',
                idShortPath
                    .Replace('\\', '/')            // just in case
                    .Replace('.', '/')             // normalize separators
                    .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(Uri.EscapeDataString));

            // no /value route: fetch full element and parse "value"
            var url = $"{_base}/submodels/{smEnc}/submodel-elements/{dotPath}";

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
            req.Headers.Accept.ParseAdd("application/json");

            using var resp = await http.SendAsync(req, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                return null;

            resp.EnsureSuccessStatusCode();

            var body = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // Expect a Property object: { "modelType": "Property", "value": "...", "valueType": "xs:double", ... }
            if (root.TryGetProperty("value", out var v))
            {
                // allow number or string
                if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d))
                    return d;

                if (v.ValueKind == JsonValueKind.String &&
                    double.TryParse(
                        v.GetString(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var ds))
                {
                    return ds;
                }
            }
            return null;
        }

        /// <inheritdoc />
        public async Task<bool> SetPropertyDoubleAsync(string submodelId,string idShortPath,double newValue,string bearerToken,CancellationToken ct = default)
        {
            string smEnc = ToBase64Url(submodelId);

            string dotPath = string.Join('.',
                idShortPath
                    .Replace('\\', '/')
                    .Replace('.', '/')
                    .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(Uri.EscapeDataString));

            // 1) Try /value route (supported by some servers)
            var valueUrl = $"{_base}/submodels/{smEnc}/submodel-elements/{dotPath}/value";
            using (var req = new HttpRequestMessage(HttpMethod.Put, valueUrl))
            {
                req.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
                req.Headers.Accept.ParseAdd("application/json");

                // send as number (BaSyx usually also accepts string; number is cleaner)
                var payload = JsonSerializer.Serialize(new { value = newValue });
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                using var resp = await http.SendAsync(req, ct);
                if (resp.IsSuccessStatusCode)
                    return true;

                if (resp.StatusCode != HttpStatusCode.NotFound &&
                    resp.StatusCode != HttpStatusCode.MethodNotAllowed)
                {
                    resp.EnsureSuccessStatusCode();
                }
            }

            // 2) Fallback: get full Property and PUT it back with updated value
            var elementUrl = $"{_base}/submodels/{smEnc}/submodel-elements/{dotPath}";
            using (var getReq = new HttpRequestMessage(HttpMethod.Get, elementUrl))
            {
                getReq.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
                getReq.Headers.Accept.ParseAdd("application/json");

                using var getResp = await http.SendAsync(getReq, ct);
                if (getResp.StatusCode == HttpStatusCode.NotFound)
                    return false;

                getResp.EnsureSuccessStatusCode();

                var body = await getResp.Content.ReadAsStringAsync(ct);

                var node = JsonNode.Parse(body)!.AsObject();
                // write numeric value:
                node["value"] = JsonValue.Create(newValue);

                var putJson = node.ToJsonString(new JsonSerializerOptions { WriteIndented = false });

                using var putReq = new HttpRequestMessage(HttpMethod.Put, elementUrl);
                putReq.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
                putReq.Headers.Accept.ParseAdd("application/json");
                putReq.Content = new StringContent(putJson, Encoding.UTF8, "application/json");

                using var putResp = await http.SendAsync(putReq, ct);
                putResp.EnsureSuccessStatusCode();
                return true;
            }
        }

        /// <summary>
        /// Encodes an idShort path segment-wise for use in URLs,
        /// preserving slashes as separators.
        /// </summary>
        /// <param name="path">The idShort path to encode.</param>
        /// <returns>The URL-encoded path string.</returns>
        private static string EncodeIdShortPath(string path)
        {
            var segs = path.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                           .Select(s => Uri.EscapeDataString(s));
            return string.Join('/', segs);
        }

        /// <summary>
        /// Converts a UTF-8 string to its Base64Url representation.
        /// </summary>
        /// <param name="input">The string to encode.</param>
        /// <returns>The Base64Url-encoded string.</returns>
        private static string ToBase64Url(string input)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var b64 = Convert.ToBase64String(bytes)
                             .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return b64;
        }

        /// <summary>
        /// Encodes a string as Base64Url as used by BaSyx for submodel identifiers.
        /// </summary>
        /// <param name="s">The string to encode.</param>
        /// <returns>The Base64Url-encoded string.</returns>
        private static string Base64UrlEncode(string s)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(s))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
