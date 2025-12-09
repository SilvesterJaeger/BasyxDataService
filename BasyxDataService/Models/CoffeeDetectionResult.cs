namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents the result of a coffee brew detection run, including
    /// the decision and diagnostic information such as peak temperature
    /// and temperature delta.
    /// </summary>
    /// <param name="Detected">
    /// Indicates whether a coffee brew event was detected based on the evaluated rules.
    /// </param>
    /// <param name="Reason">
    /// Human-readable explanation of the decision, including evaluated thresholds.
    /// </param>
    /// <param name="Peak">
    /// The maximum temperature observed within the analyzed window, if available.
    /// </param>
    /// <param name="Delta">
    /// The temperature difference (peak minus minimum) within the analyzed window,
    /// if available.
    /// </param>
    public sealed record CoffeeDetectionResult(bool Detected,string Reason,double? Peak,double? Delta);
}
