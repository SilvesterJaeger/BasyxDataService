using BasyxDataService.Settings;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;

namespace BasyxDataService.Controllers
{

    [ApiController]
    [Route("api/linkedsegmentproxy")]
    [EnableCors("AllowAll")]
    public class LinkedSegmentProxyController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private readonly InfluxDbSettings _influxSettings;

        /// <summary>
        /// Initializes a new instance of the <see cref="LinkedSegmentProxyController"/> class.
        /// </summary>
        /// <param name="httpClientFactory">
        /// Factory used to create an <see cref="HttpClient"/> for forwarding requests to InfluxDB.
        /// </param>
        /// <param name="influxOptions">
        /// Strongly typed InfluxDB settings containing URL, token and organization.
        /// </param>
        public LinkedSegmentProxyController(IHttpClientFactory httpClientFactory,IOptions<InfluxDbSettings> influxOptions)
        {
            _httpClient = httpClientFactory.CreateClient();
            _influxSettings = influxOptions.Value;
        }

        /// <summary>
        /// Proxies a Flux query to the InfluxDB <c>/api/v2/query</c> endpoint and returns
        /// the raw response (typically CSV) back to the caller.
        /// </summary>
        /// <param name="fluxQuery">
        /// The Flux query text to be sent directly to InfluxDB as
        /// <c>application/vnd.flux</c> payload.
        /// </param>
        /// <returns>
        /// The response body from InfluxDB, forwarded as-is to the client with the
        /// original content type when available.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> ProxyRequest([FromBody] string fluxQuery)
        {
            var requestMessage = new HttpRequestMessage(
                HttpMethod.Post,
                $"{_influxSettings.Url}/api/v2/query?org={_influxSettings.Org}"
            );

            // Set authorization header
            requestMessage.Headers.Authorization =
                new AuthenticationHeaderValue("Token", _influxSettings.Token);

            // Request CSV response
            requestMessage.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/csv"));

            // Send Flux query directly (no JSON wrapping)
            requestMessage.Content = new StringContent(
                fluxQuery,
                Encoding.UTF8,
                "application/vnd.flux");

            var response = await _httpClient.SendAsync(requestMessage);

            var content = await response.Content.ReadAsStringAsync();

            // Forward response as-is
            return Content(
                content,
                response.Content.Headers.ContentType?.ToString() ?? "text/plain");
        }
    }
}
