namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents a request to execute a query against the underlying data source
    /// (for example InfluxDB or another time series backend).
    /// </summary>
    public class QueryRequest
    {
        /// <summary>
        /// Gets or sets the query expression to be executed by the data service.
        /// The concrete query language depends on the configured backend
        /// (e.g. Flux for InfluxDB).
        /// </summary>
        public string? Query { get; set; }
    }
}
