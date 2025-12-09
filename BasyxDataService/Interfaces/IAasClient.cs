namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Defines an abstraction for accessing Asset Administration Shell (AAS)
    /// submodels and property values via HTTP.
    /// </summary>
    public interface IAasClient
    {
        /// <summary>
        /// Retrieves the raw JSON representation of a submodel from the AAS repository.
        /// </summary>
        /// <param name="identifierOrEncoded">
        /// The submodel identifier (plain text) or its Base64Url-encoded representation.
        /// </param>
        /// <param name="alreadyEncoded">
        /// <c>true</c> if <paramref name="identifierOrEncoded"/> is already Base64Url-encoded;
        /// otherwise the identifier is encoded before the request is sent.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains
        /// the raw JSON string returned by the AAS repository.
        /// </returns>
        Task<string> GetSubmodelRawAsync(string identifierOrEncoded,bool alreadyEncoded = false,CancellationToken ct = default);

        /// <summary>
        /// Retrieves a submodel element as a JSON string from the AAS repository.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel that contains the element.</param>
        /// <param name="idShortPath">
        /// The idShort path of the submodel element. Both slash-separated (e.g. "Foo/Bar")
        /// and dot-separated (e.g. "Foo.Bar") paths are supported.
        /// </param>
        /// <param name="bearerToken">
        /// A bearer token used to authenticate against the AAS repository.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains
        /// the JSON representation of the submodel element if it exists, or <c>null</c>
        /// if the element is not found.
        /// </returns>
        Task<string?> GetPropertyStringAsync(string submodelId,string idShortPath,string bearerToken,CancellationToken ct = default);

        /// <summary>
        /// Retrieves the numeric <c>value</c> of a property element as <see cref="double"/>.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel that contains the property.</param>
        /// <param name="idShortPath">
        /// The idShort path of the property. Both slash-separated and dot-separated
        /// paths are supported.
        /// </param>
        /// <param name="bearerToken">
        /// A bearer token used to authenticate against the AAS repository.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains
        /// the parsed numeric value of the property, or <c>null</c> if the element
        /// does not exist or cannot be parsed as a <see cref="double"/>.
        /// </returns>
        Task<double?> GetPropertyDoubleAsync(string submodelId,string idShortPath,string bearerToken,CancellationToken ct = default);

        /// <summary>
        /// Updates the numeric <c>value</c> of a property element in the AAS repository.
        /// </summary>
        /// <param name="submodelId">The identifier of the submodel that contains the property.</param>
        /// <param name="idShortPath">
        /// The idShort path of the property. Both slash-separated and dot-separated
        /// paths are supported.
        /// </param>
        /// <param name="newValue">The new numeric value to be written.</param>
        /// <param name="bearerToken">
        /// A bearer token used to authenticate against the AAS repository.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the HTTP request.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result is
        /// <c>true</c> if the value was successfully updated; otherwise <c>false</c>
        /// when the target element does not exist.
        /// </returns>
        Task<bool> SetPropertyDoubleAsync(string submodelId,string idShortPath,double newValue,string bearerToken,CancellationToken ct = default);
    }
}
