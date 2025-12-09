namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides functionality to acquire access tokens from a Keycloak server.
    /// </summary>
    public interface IKeycloakTokenService
    {
        /// <summary>
        /// Requests an access token from Keycloak using the configured client
        /// and user credentials.
        /// </summary>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the access token as a string.
        /// </returns>
        Task<string> GetAccessTokenAsync(CancellationToken ct = default);
    }
}
