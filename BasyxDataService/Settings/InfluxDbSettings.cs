namespace BasyxDataService.Settings
{
    /// <summary>
    /// Represents configuration options for connecting to an InfluxDB instance.
    /// </summary>
    public class InfluxDbSettings
    {
        /// <summary>
        /// Gets or sets the base URL of the InfluxDB server
        /// (e.g. http://localhost:8086).
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the API token used to authenticate against InfluxDB.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the InfluxDB organization name or identifier.
        /// </summary>
        public string Org { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the default bucket name used to store or query data.
        /// </summary>
        public string Bucket { get; set; } = string.Empty;
    }
}
