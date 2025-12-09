namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents the outcome of a coffee workflow run, including whether
    /// a brew was detected and whether the predictive maintenance value
    /// in the AAS was successfully updated.
    /// </summary>
    /// <param name="Detected">
    /// Indicates whether a coffee brew event was detected based on the
    /// configured detection rules.
    /// </param>
    /// <param name="Updated">
    /// Indicates whether the predictive property in the AAS was successfully updated.
    /// </param>
    /// <param name="PreviousValue">
    /// The previous numeric value of the predictive property before the update,
    /// if it could be read.
    /// </param>
    /// <param name="NewValue">
    /// The new numeric value of the predictive property after the update,
    /// if the update succeeded.
    /// </param>
    /// <param name="Reason">
    /// Optional diagnostic information, for example an explanation why no brew
    /// was detected or why the update failed.
    /// </param>
    public sealed record CoffeeWorkflowResult(bool Detected,bool Updated,double? PreviousValue,double? NewValue,string? Reason);
}
