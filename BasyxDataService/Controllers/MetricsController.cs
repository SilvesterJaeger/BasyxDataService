using BasyxDataService.Interfaces;
using BasyxDataService.Services;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace BasyxDataService.Controllers
{
    /// <summary>
    /// Provides metric-related endpoints for querying temperature data from InfluxDB
    /// and for detecting coffee brew events, including an optional workflow that
    /// updates predictive maintenance values in the AAS.
    /// </summary>
    [ApiController]
    [Route("api/metrics")]
    [EnableCors("AllowAll")]
    public sealed class MetricsController(IInfluxQueryService influx) : ControllerBase
    {
        /// <summary>
        /// Returns temperature data as CSV for a given topic and relative time window.
        /// </summary>
        /// <param name="minutes">
        /// Size of the time window in minutes (minimum 1). Measured backwards from "now".
        /// </param>
        /// <param name="topic">
        /// MQTT topic for which the temperature values should be queried
        /// (default: <c>esp32/temperature</c>).
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// The InfluxDB query result as <c>text/csv</c>.
        /// </returns>
        /// <remarks>
        /// Example:
        /// <c>GET /api/metrics/temperature?minutes=1&amp;topic=esp32/temperature</c>
        /// </remarks>
        [HttpGet("temperature")]
        public async Task<IActionResult> GetTemperature([FromQuery] int minutes = 1,[FromQuery] string topic = "esp32/temperature",CancellationToken ct = default)
        {
            if (minutes <= 0) minutes = 1;
            var csv = await influx.QueryTemperatureAsync(topic, window: TimeSpan.FromMinutes(minutes), ct: ct);
            return Content(csv, "text/csv");
        }

        /// <summary>
        /// Returns temperature data as CSV for a given topic and absolute time range.
        /// </summary>
        /// <param name="start">Start timestamp (UTC or offset) of the query range.</param>
        /// <param name="end">
        /// Optional end timestamp of the query range. If omitted, the current UTC time is used.
        /// </param>
        /// <param name="topic">
        /// MQTT topic for which the temperature values should be queried
        /// (default: <c>esp32/temperature</c>).
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// The InfluxDB query result as <c>text/csv</c>.
        /// </returns>
        /// <remarks>
        /// Example:
        /// <c>GET /api/metrics/temperature/range?start=2025-09-21T12:00:00Z&amp;end=2025-09-21T12:05:00Z&amp;topic=esp32/temperature</c>
        /// </remarks>
        [HttpGet("temperature/range")]
        public async Task<IActionResult> GetTemperatureRange([FromQuery] DateTimeOffset start,[FromQuery] DateTimeOffset? end,[FromQuery] string topic = "esp32/temperature",CancellationToken ct = default)
        {
            var csv = await influx.QueryTemperatureAsync(topic, start: start, end: end, ct: ct);
            return Content(csv, "text/csv");
        }

        /// <summary>
        /// Detects whether a coffee brew event occurred within the given time window
        /// based on temperature data for the specified topic.
        /// </summary>
        /// <param name="detector">
        /// Service that performs the brew detection based on temperature readings.
        /// </param>
        /// <param name="minutes">
        /// Size of the time window in minutes to be analyzed (minimum 1).
        /// </param>
        /// <param name="topic">
        /// MQTT topic providing the temperature values (default: <c>esp32/temperature</c>).
        /// </param>
        /// <param name="maxTemp">
        /// Minimum peak temperature in degrees Celsius required to qualify as a brew event.
        /// </param>
        /// <param name="riseDelta">
        /// Minimum temperature difference (peak minus minimum) in degrees Celsius within
        /// the window that must be exceeded.
        /// </param>
        /// <param name="useSlope">
        /// If set to <c>true</c>, an additional slope-based rule is applied.
        /// </param>
        /// <param name="minSlopeDegPerSec">
        /// Minimum temperature slope in degrees Celsius per second required
        /// when slope detection is enabled.
        /// </param>
        /// <param name="slopeWindowSeconds">
        /// Time window in seconds over which the slope is evaluated.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// Always returns JSON with the fields <c>detected</c>, <c>reason</c>,
        /// <c>peak</c> and <c>delta</c>, even if no data is available.
        /// </returns>
        /// <remarks>
        /// Example:
        /// <c>GET /api/metrics/coffee-made?minutes=1&amp;topic=esp32/temperature</c>
        /// </remarks>
        [HttpGet("coffee-made")]
        [Produces("application/json")]
        public async Task<IActionResult> CoffeeMade([FromServices] ICoffeeDetectionService detector,[FromQuery] int minutes = 1,[FromQuery] string topic = "esp32/temperature",[FromQuery] double maxTemp = 60.0,[FromQuery] double riseDelta = 12.0,[FromQuery] bool useSlope = false,[FromQuery] double minSlopeDegPerSec = 0.5,[FromQuery] int slopeWindowSeconds = 5,CancellationToken ct = default)
        {
            if (minutes <= 0) minutes = 1;

            var res = await detector.DetectBrewAsync(
                topic: topic,
                window: TimeSpan.FromMinutes(minutes),
                maxTemp: maxTemp,
                riseDelta: riseDelta,
                useSlope: useSlope,
                minSlopeDegPerSec: minSlopeDegPerSec,
                slopeWindowSeconds: slopeWindowSeconds,
                ct: ct);

            // Always return JSON – even if no data is available
            return Ok(new
            {
                detected = res.Detected,
                reason = res.Reason,
                peak = res.Peak,
                delta = res.Delta
            });
        }

        /// <summary>
        /// Complete workflow: detect a coffee brew event and, if detected,
        /// decrement the configured AAS remaining useful lifetime property by one.
        /// </summary>
        /// <param name="workflow">
        /// Workflow service that ties together brew detection and AAS update.
        /// </param>
        /// <param name="minutes">
        /// Size of the time window in minutes to be analyzed.
        /// </param>
        /// <param name="topic">
        /// MQTT topic providing the temperature values (default: <c>esp32/temperature</c>).
        /// </param>
        /// <param name="maxTemp">
        /// Minimum peak temperature in degrees Celsius required to qualify as a brew event.
        /// </param>
        /// <param name="riseDelta">
        /// Minimum temperature difference (peak minus minimum) in degrees Celsius.
        /// </param>
        /// <param name="useSlope">
        /// If set to <c>true</c>, an additional slope-based rule is applied.
        /// </param>
        /// <param name="minSlopeDegPerSec">
        /// Minimum temperature slope in degrees Celsius per second required
        /// when slope detection is enabled.
        /// </param>
        /// <param name="slopeWindowSeconds">
        /// Time window in seconds over which the slope is evaluated.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// JSON with <c>detected</c>, <c>updated</c>, <c>previous</c>, <c>current</c>
        /// and <c>reason</c>, describing both detection and AAS update result.
        /// </returns>
        /// <remarks>
        /// Example:
        /// <c>POST /api/metrics/coffee-made/workflow?minutes=1&amp;topic=esp32/temperature</c>
        /// </remarks>
        [HttpPost("coffee-made/workflow")]
        [Produces("application/json")]
        public async Task<IActionResult> CoffeeMadeWorkflow([FromServices] ICoffeeWorkflowService workflow,[FromQuery] int minutes = 1,[FromQuery] string topic = "esp32/temperature",[FromQuery] double maxTemp = 60.0,[FromQuery] double riseDelta = 12.0,[FromQuery] bool useSlope = false,[FromQuery] double minSlopeDegPerSec = 0.5,[FromQuery] int slopeWindowSeconds = 5,CancellationToken ct = default)
        {
            var res = await workflow.RunAsync(
                minutes, topic, maxTemp, riseDelta, useSlope, minSlopeDegPerSec, slopeWindowSeconds, ct);

            return Ok(new
            {
                detected = res.Detected,
                updated = res.Updated,
                previous = res.PreviousValue,
                current = res.NewValue,
                reason = res.Reason
            });
        }
    }
}
