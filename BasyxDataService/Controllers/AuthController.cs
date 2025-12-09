#if DEBUG
using BasyxDataService.Interfaces;
using BasyxDataService.Services;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace BasyxDataService.Controllers
{
    /// <summary>
    /// Provides a simple façade endpoint to obtain an access token from Keycloak.
    /// This allows frontend or other services to request a token without talking
    /// to Keycloak directly.
    /// </summary>
    [EnableCors("AllowAll")]
    [ApiController]
    [Route("auth")]
    public sealed class AuthController(IKeycloakTokenService tokenSvc) : ControllerBase
    {
        /// <summary>
        /// Returns a Keycloak access token using the configured credentials.
        /// </summary>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// A JSON object containing the <c>access_token</c> property.
        /// </returns>
        /// <remarks>
        /// Example: <c>GET /auth/token</c>
        /// </remarks>
        [HttpGet("token")]
        [Produces("application/json")]
        public async Task<IActionResult> GetToken(CancellationToken ct)
        {
            var token = await tokenSvc.GetAccessTokenAsync(ct);
            return Ok(new { access_token = token });
        }
    }
}
#endif