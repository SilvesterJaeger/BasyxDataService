namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents configuration options for updating a predictive maintenance
    /// related property in an AAS submodel (e.g. remaining useful lifetime).
    /// </summary>
    public sealed class PredictiveSettings
    {
        /// <summary>
        /// Gets or sets the identifier of the target submodel
        /// that contains the predictive maintenance property.
        /// </summary>
        public string SubmodelId { get; set; } = "";

        /// <summary>
        /// Gets or sets the path to the property within the submodel
        /// that should be updated (for example a remaining lifetime counter).
        /// </summary>
        public string PropertyPath { get; set; } = "";

        /// <summary>
        /// Gets or sets a value indicating whether the updated value
        /// should be clamped at zero to avoid negative remaining lifetime.
        /// </summary>
        public bool ClampAtZero { get; set; } = true;
    }
}
