using System;

namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides a low-level query API against InfluxDB that returns
    /// the raw CSV response of a Flux query for a given MQTT topic.
    /// </summary>
    public interface IInfluxQueryService
    {
        /// <summary>
        /// Executes a Flux query against InfluxDB to retrieve temperature
        /// data for the specified topic and time range and returns the
        /// raw CSV response as a string.
        /// </summary>
        /// <param name="topic">
        /// The MQTT topic whose temperature values should be queried
        /// (e.g. "esp32/temperature").
        /// </param>
        /// <param name="window">
        /// Optional relative time window (e.g. last minute). If set,
        /// an Influx <c>range(start: -X)</c> will be generated.
        /// Ignored when <paramref name="start"/> is provided.
        /// </param>
        /// <param name="start">
        /// Optional absolute start timestamp. When provided, an absolute
        /// <c>range(start: ..., stop: ...)</c> clause is generated.
        /// </param>
        /// <param name="end">
        /// Optional absolute end timestamp. Only used when
        /// <paramref name="start"/> is provided. If <c>null</c>,
        /// the current UTC time is used as end timestamp.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the CSV response returned by InfluxDB.
        /// </returns>
        Task<string> QueryTemperatureAsync(string topic,TimeSpan? window = null,DateTimeOffset? start = null,DateTimeOffset? end = null,CancellationToken ct = default);
    }
}
