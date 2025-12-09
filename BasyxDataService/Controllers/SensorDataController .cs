using BasyxDataService.Models;
using BasyxDataService.Services;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace BasyxDataService.Controllers
{
    /// <summary>
    /// Provides endpoints to read sensor data (e.g. temperature) from InfluxDB
    /// via the <see cref="InfluxDbService"/> abstraction.
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    [EnableCors("AllowAll")]
    public class SensorDataController : ControllerBase
    {
        private readonly InfluxDbService _influxDbService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SensorDataController"/> class.
        /// </summary>
        /// <param name="influxDbService">
        /// Service used to query temperature data and execute custom Flux queries
        /// against InfluxDB.
        /// </param>
        public SensorDataController(InfluxDbService influxDbService)
        {
            _influxDbService = influxDbService;
        }

        /// <summary>
        /// Returns the latest temperature measurement from InfluxDB for the
        /// configured MQTT topic.
        /// </summary>
        /// <returns>
        /// 404 if no data is available, otherwise JSON containing <c>Value</c>
        /// and <c>Timestamp</c> (ISO 8601).
        /// </returns>
        [HttpGet("temperature/latest")]
        public async Task<IActionResult> GetLatestTemperature()
        {
            var records = await _influxDbService.QueryTemperatureAsync();
            if (records == null || !records.Records.Any())
            {
                return NotFound("No temperature data found.");
            }

            var latest = records.Records.First();

            var result = new
            {
                Value = latest.GetValueByKey("_value"),
                Timestamp = latest.GetTime()?.ToDateTimeOffset().ToString("o")
            };

            return Ok(result);
        }

        /// <summary>
        /// Returns a temperature time series for the last hour as a JSON array.
        /// The structure of the returned objects is aligned with the AAS
        /// TimeSeries submodel expectations (e.g. RecordCount, StartTime, State, value).
        /// </summary>
        /// <returns>
        /// JSON array with time series entries produced by
        /// <see cref="InfluxDbService.QueryTemperatureSeriesAsync"/>.
        /// </returns>
        [HttpGet("temperature/series")]
        public async Task<IActionResult> GetTemperatureSeries()
        {
            var series = await _influxDbService.QueryTemperatureSeriesAsync();
            return Ok(series);
        }

        /// <summary>
        /// Executes a custom Flux query against InfluxDB and returns the result
        /// as a CSV payload wrapped in a JSON object.
        /// </summary>
        /// <param name="query">
        /// The Flux query text to execute. Must not be null or whitespace.
        /// </param>
        /// <returns>
        /// 400 if the query is empty, 500 in case of an execution error,
        /// otherwise JSON containing a single property <c>result</c> with
        /// the CSV string.
        /// </returns>
        [HttpPost("temperature/custom-query")]
        public async Task<IActionResult> ExecuteCustomQuery([FromBody] string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("Query must not be empty.");

            try
            {
                var result = await _influxDbService.ExecuteCustomQueryAsCsvAsync(query);

                // return CSV content wrapped into JSON
                return new JsonResult(new { result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error executing query: {ex.Message}");
            }
        }
    }
}
