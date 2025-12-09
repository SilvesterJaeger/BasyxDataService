using BasyxDataService.Models;

namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides functionality to detect coffee brew events based on
    /// temperature data from a time series backend.
    /// </summary>
    public interface ICoffeeDetectionService
    {
        /// <summary>
        /// Analyzes temperature data for a given topic and time window
        /// to determine whether a coffee brew event has occurred.
        /// </summary>
        /// <param name="topic">
        /// The topic or series identifier used to query temperature data
        /// from the underlying time series store (e.g. InfluxDB).
        /// </param>
        /// <param name="window">
        /// The time window that should be analyzed, measured backwards from "now".
        /// </param>
        /// <param name="maxTemp">
        /// The minimum peak temperature in degrees Celsius required to qualify
        /// as a valid brew event.
        /// </param>
        /// <param name="riseDelta">
        /// The minimum temperature difference (peak minus minimum) in degrees Celsius
        /// within the window that must be exceeded.
        /// </param>
        /// <param name="useSlope">
        /// If set to <c>true</c>, an additional slope check is applied based on
        /// the rate of temperature change.
        /// </param>
        /// <param name="minSlopeDegPerSec">
        /// The minimum temperature slope in degrees Celsius per second that must be
        /// reached within the configured slope window when <paramref name="useSlope"/> is enabled.
        /// </param>
        /// <param name="slopeWindowSeconds">
        /// The time window in seconds used for calculating the temperature slope.
        /// </param>
        /// <param name="ct">
        /// A cancellation token that can be used to cancel the operation.
        /// </param>
        /// <returns>
        /// A task representing the asynchronous operation. The result describes whether
        /// a brew was detected and provides diagnostic details.
        /// </returns>
        Task<CoffeeDetectionResult> DetectBrewAsync(string topic,TimeSpan window,double maxTemp = 60.0,double riseDelta = 12.0,bool useSlope = false,double minSlopeDegPerSec = 0.5,int slopeWindowSeconds = 5,CancellationToken ct = default);
    }
}
