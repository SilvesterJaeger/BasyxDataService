using BasyxDataService.Interfaces;
using BasyxDataService.Services;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace BasyxDataService.Controllers
{
    /// <summary>
    /// Provides helper endpoints to access AAS submodels and properties
    /// via the BaSyx AAS repository. This controller acts as a small
    /// façade so that the frontend and other services do not need to
    /// talk to BaSyx directly.
    /// </summary>
    [EnableCors("AllowAll")]
    [ApiController]
    [Route("aas")]
    public sealed class AasController(IAasClient aas) : ControllerBase
    {
        /// <summary>
        /// Gets a submodel by its plain-text identifier. The identifier is
        /// Base64Url-encoded internally before calling the AAS repository.
        /// </summary>
        /// <param name="identifier">
        /// The plain-text submodel identifier (e.g. an IDTA SubmodelTemplate ID).
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// The raw submodel JSON as returned by the AAS repository.
        /// </returns>
        /// <remarks>
        /// Example:
        /// <c>GET /aas/submodels/by-id?identifier=https://admin-shell.io/idta/SubmodelTemplate/CarbonFootprint/1/0</c>
        /// </remarks>
        [HttpGet("submodels/by-id")]
        [Produces("application/json")]
        public async Task<IActionResult> GetByIdentifier([FromQuery] string identifier,CancellationToken ct)=> Content(await aas.GetSubmodelRawAsync(identifier, alreadyEncoded: false, ct),"application/json");

        /// <summary>
        /// Gets a submodel by its already Base64Url-encoded identifier.
        /// </summary>
        /// <param name="idEncoded">
        /// The Base64Url-encoded submodel identifier, as used by BaSyx in paths.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// The raw submodel JSON as returned by the AAS repository.
        /// </returns>
        /// <remarks>
        /// Example: <c>GET /aas/submodels/aHR0cHM6Ly9leGFtcGxlLmNvbS8uLi4</c>
        /// </remarks>
        [HttpGet("submodels/{idEncoded}")]
        [Produces("application/json")]
        public async Task<IActionResult> GetByEncoded([FromRoute] string idEncoded,CancellationToken ct)=> Content(await aas.GetSubmodelRawAsync(idEncoded, alreadyEncoded: true, ct),"application/json");

        /// <summary>
        /// Reads an AAS property as a raw JSON element (string) from a submodel.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel containing the property.</param>
        /// <param name="path">
        /// The idShort path of the property (slash or dot separated,
        /// e.g. <c>Component/RemainingUsefulLifetime</c>).
        /// </param>
        /// <param name="tokenSvc">
        /// Service used to acquire a Keycloak access token for the AAS call.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// 404 if the property does not exist, otherwise a JSON object containing
        /// <c>submodelId</c>, <c>path</c> and the raw <c>value</c>.
        /// </returns>
        [HttpGet("property/string")]
        [Produces("application/json")]
        public async Task<IActionResult> GetPropertyString([FromQuery] string submodelId,[FromQuery] string path,[FromServices] IKeycloakTokenService tokenSvc,CancellationToken ct)
        {
            var token = await tokenSvc.GetAccessTokenAsync(ct);
            var value = await aas.GetPropertyStringAsync(submodelId, path, token, ct);

            if (value is null)
                return NotFound(new { message = "Property not found." });

            return Ok(new { submodelId, path, value });
        }

        /// <summary>
        /// Reads an AAS property as a numeric <c>double</c> value from a submodel.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel containing the property.</param>
        /// <param name="path">
        /// The idShort path of the property (slash or dot separated).
        /// </param>
        /// <param name="tokenSvc">
        /// Service used to acquire a Keycloak access token for the AAS call.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// 404 if the property does not exist or is not numeric, otherwise a JSON
        /// object containing <c>submodelId</c>, <c>path</c> and the numeric <c>value</c>.
        /// </returns>
        [HttpGet("property/double")]
        [Produces("application/json")]
        public async Task<IActionResult> GetPropertyDouble([FromQuery] string submodelId,[FromQuery] string path,[FromServices] IKeycloakTokenService tokenSvc,CancellationToken ct)
        {
            var token = await tokenSvc.GetAccessTokenAsync(ct);
            var value = await aas.GetPropertyDoubleAsync(submodelId, path, token, ct);

            if (value is null)
                return NotFound(new { message = "Property nicht gefunden oder nicht numerisch." });

            return Ok(new { submodelId, path, value });
        }

        /// <summary>
        /// Updates an AAS property with a new numeric <c>double</c> value.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel containing the property.</param>
        /// <param name="path">
        /// The idShort path of the property to update (slash or dot separated).
        /// </param>
        /// <param name="value">The new numeric value to write.</param>
        /// <param name="tokenSvc">
        /// Service used to acquire a Keycloak access token for the AAS call.
        /// </param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// 404 if the property does not exist, otherwise 200 OK with
        /// <c>submodelId</c>, <c>path</c> and the written <c>value</c>.
        /// </returns>
        [HttpPut("property/double")]
        [Produces("application/json")]
        public async Task<IActionResult> SetPropertyDouble([FromQuery] string submodelId,[FromQuery] string path,[FromQuery] double value,[FromServices] IKeycloakTokenService tokenSvc,CancellationToken ct)
        {
            var token = await tokenSvc.GetAccessTokenAsync(ct);

            var ok = await aas.SetPropertyDoubleAsync(submodelId, path, value, token, ct);
            if (!ok)
                return NotFound(new { message = "Property nicht gefunden." });

            return Ok(new { submodelId, path, value });
        }
    }
}
