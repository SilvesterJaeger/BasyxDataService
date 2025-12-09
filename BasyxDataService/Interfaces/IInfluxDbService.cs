using InfluxDB.Client.Core.Flux.Domain;

namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides high-level query operations against an InfluxDB instance
    /// used by the data service (e.g. for temperature and custom queries).
    /// </summary>
    public interface IInfluxDbService
    {
        /// <summary>
        /// Executes a predefined query that returns the latest temperature value
        /// for the configured MQTT topic from InfluxDB.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the first <see cref="FluxTable"/> returned by InfluxDB,
        /// or <c>null</c> if no table is available.
        /// </returns>
        Task<FluxTable?> QueryTemperatureAsync();

        /// <summary>
        /// Executes a predefined query that returns a temperature time series
        /// for the last hour for the configured MQTT topic.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// is a sequence of anonymous objects containing timestamp and value
        /// plus some additional metadata fields suitable for the AAS TimeSeries
        /// submodel.
        /// </returns>
        Task<IEnumerable<object>> QueryTemperatureSeriesAsync();

        /// <summary>
        /// Executes an arbitrary Flux query and returns the result as a
        /// CSV string with exactly two columns: timestamp and numeric value.
        /// </summary>
        /// <param name="query">The Flux query to execute.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the CSV payload as a string.
        /// </returns>
        Task<string> ExecuteCustomQueryAsCsvAsync(string query);
    }
}
