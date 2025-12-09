using System.Text;
using BasyxDataService.Interfaces;
using BasyxDataService.Settings;
using InfluxDB.Client;
using InfluxDB.Client.Core.Flux.Domain;
using Microsoft.Extensions.Options;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Default implementation of <see cref="IInfluxDbService"/> that uses
    /// the official InfluxDB .NET client to execute Flux queries against
    /// a configured InfluxDB instance.
    /// </summary>
    public class InfluxDbService : IInfluxDbService
    {
        private readonly InfluxDBClient _client;
        private readonly InfluxDbSettings _settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="InfluxDbService"/> class.
        /// </summary>
        /// <param name="settings">
        /// Strongly typed InfluxDB settings containing URL, token, organization
        /// and bucket name.
        /// </param>
        public InfluxDbService(IOptions<InfluxDbSettings> settings)
        {
            _settings = settings.Value;
            _client = InfluxDBClientFactory.Create(_settings.Url, _settings.Token.ToCharArray());
        }

        /// <inheritdoc />
        public async Task<FluxTable?> QueryTemperatureAsync()
        {
            var queryApi = _client.GetQueryApi();

            var query = $@"
                from(bucket: ""{_settings.Bucket}"")
                |> range(start: -5m)
                |> filter(fn: (r) => r._measurement == ""mqtt_consumer"")
                |> filter(fn: (r) => r._field == ""value"")
                |> filter(fn: (r) => r.topic == ""esp32/temperature"")
                |> last()";

            var tables = await queryApi.QueryAsync(query, _settings.Org);
            return tables.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<object>> QueryTemperatureSeriesAsync()
        {
            var queryApi = _client.GetQueryApi();

            var query = $@"
                from(bucket: ""{_settings.Bucket}"")
                |> range(start: -1h)
                |> filter(fn: (r) => r._measurement == ""mqtt_consumer""
                    and r._field == ""value""
                    and r.topic == ""esp32/temperature"")
            ";

            var tables = await queryApi.QueryAsync(query, _settings.Org);

            return tables.SelectMany(table => table.Records.Select(record => new
            {
                RecordCount = 1,
                StartTime = record.GetTime()?.ToDateTimeOffset().ToString("o"),
                EndTime = record.GetTime()?.ToDateTimeOffset().ToString("o"),
                Duration = 0,
                SamplingInterval = 0,
                SamplingRate = 0,
                State = "OK",
                LastUpdate = record.GetTime()?.ToDateTimeOffset().ToString("o"),
                value = record.GetValueByKey("_value")
            }));
        }

        /// <inheritdoc />
        public async Task<string> ExecuteCustomQueryAsCsvAsync(string query)
        {
            var queryApi = _client.GetQueryApi();
            var tables = await queryApi.QueryAsync(query, _settings.Org);

            var sb = new StringBuilder();
            // Only two columns: ISO-8601 timestamp and numeric value.
            sb.AppendLine("Time,sampleAccelerationX");

            foreach (var table in tables)
            {
                foreach (var record in table.Records)
                {
                    var time = record.GetTime()?.ToDateTimeOffset().ToString("o") ?? string.Empty;
                    var valueObj = record.GetValueByKey("_value");
                    var value = string.Empty;

                    if (valueObj != null &&
                        double.TryParse(
                            valueObj.ToString(),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out var parsedValue))
                    {
                        value = parsedValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }

                    if (!string.IsNullOrEmpty(time) && !string.IsNullOrEmpty(value))
                    {
                        sb.AppendLine($"{time},{value}");
                    }
                }
            }

            return sb.ToString().Trim();
        }
    }
}
