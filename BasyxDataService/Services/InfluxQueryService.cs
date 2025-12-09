using System.Net.Http.Headers;
using System.Text;
using BasyxDataService.Interfaces;
using BasyxDataService.Settings;
using Microsoft.Extensions.Options;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Default implementation of <see cref="IInfluxQueryService"/> that talks
    /// directly to the InfluxDB HTTP API using an <see cref="HttpClient"/> and
    /// sends Flux queries as <c>application/vnd.flux</c>.
    /// </summary>
    public sealed class InfluxQueryService : IInfluxQueryService
    {
        private readonly HttpClient _http;
        private readonly InfluxDbSettings _cfg;

        /// <summary>
        /// Initializes a new instance of the <see cref="InfluxQueryService"/> class.
        /// </summary>
        /// <param name="f">
        /// The HTTP client factory used to create an <see cref="HttpClient"/> instance.
        /// </param>
        /// <param name="opt">
        /// Strongly typed InfluxDB settings containing URL, token, organization and bucket.
        /// </param>
        public InfluxQueryService(IHttpClientFactory f, IOptions<InfluxDbSettings> opt)
        {
            _http = f.CreateClient();
            _cfg = opt.Value;
        }

        /// <inheritdoc />
        public async Task<string> QueryTemperatureAsync(string topic,TimeSpan? window = null,DateTimeOffset? start = null,DateTimeOffset? end = null,CancellationToken ct = default)
        {
            // Flux range: either relative window OR absolute times (ISO 8601)
            string range;
            if (start.HasValue)
            {
                var startIso = start.Value.ToString("o");
                var endIso = (end ?? DateTimeOffset.UtcNow).ToString("o");
                range = $@"|> range(start: time(v: ""{startIso}""), stop: time(v: ""{endIso}""))";
            }
            else
            {
                var seconds = (int)(window ?? TimeSpan.FromMinutes(1)).TotalSeconds;
                range = $@"|> range(start: -{seconds}s)";
            }

            // Flux query (slightly compacted, map left as in original)
            var flux = $@"
from(bucket: ""{_cfg.Bucket}"")
  {range}
  |> filter(fn: (r) =>
       r[""_measurement""] == ""mqtt_consumer"" and
       r[""_field""] == ""value"" and
       r[""topic""] == ""{topic}""
  )
  |> map(fn: (r) => ({{ _time: r._time, _value: r._value, topic: ""_value"" }}))
  |> keep(columns: [""_time"", ""_value"", ""topic""])
  |> yield()";

            var url = $"{_cfg.Url}/api/v2/query?org={_cfg.Org}";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);

            req.Headers.Authorization = new AuthenticationHeaderValue("Token", _cfg.Token);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/csv"));
            req.Content = new StringContent(flux, Encoding.UTF8, "application/vnd.flux");

            using var resp = await _http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();

            return await resp.Content.ReadAsStringAsync(ct);
        }
    }
}
