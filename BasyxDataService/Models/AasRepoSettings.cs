namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents configuration options for accessing the AAS repository
    /// (e.g. the BaSyx AAS environment or AAS registry service).
    /// </summary>
    public sealed class AasRepoSettings
    {
        /// <summary>
        /// Gets the base URL of the AAS repository that the data service
        /// communicates with (for example: https://localhost:8081/aas).
        /// </summary>
        public string BaseUrl { get; init; } = "";
    }
}
