namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents configuration options required to authenticate against a Keycloak server.
    /// </summary>
    public class KeycloakOptions
    {
        /// <summary>
        /// Gets or sets the base authority URL of the Keycloak server.
        /// </summary>
        public string Authority { get; set; } = "";

        /// <summary>
        /// Gets or sets the relative or absolute URL of the Keycloak token endpoint.
        /// </summary>
        public string TokenEndpoint { get; set; } = "";

        /// <summary>
        /// Gets or sets the client identifier used to authenticate against Keycloak.
        /// </summary>
        public string ClientId { get; set; } = "";

        /// <summary>
        /// Gets or sets the client secret used for confidential client authentication.
        /// </summary>
        public string ClientSecret { get; set; } = "";

        /// <summary>
        /// Gets or sets the username used for resource owner password credentials flow (if applicable).
        /// </summary>
        public string Username { get; set; } = "";

        /// <summary>
        /// Gets or sets the password used for resource owner password credentials flow (if applicable).
        /// </summary>
        public string Password { get; set; } = "";
    }
}
