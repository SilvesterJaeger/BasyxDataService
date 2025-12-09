using BasyxDataService.Models;
using BasyxDataService.Services;

namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides the workflow that combines coffee detection with updating
    /// a predictive maintenance property in the AAS.
    /// </summary>
    public interface ICoffeeWorkflowService
    {
        /// <summary>
        /// Runs the coffee workflow: detects a brew event based on sensor data
        /// and, if detected, decrements the configured predictive maintenance
        /// property (e.g. remaining useful lifetime) in the AAS.
        /// </summary>
        /// <param name="minutes">
        /// The size of the time window, in minutes, that should be analyzed
        /// for a potential coffee brew event.
        /// </param>
        /// <param name="topic">
        /// The topic or series identifier used to query temperature data
        /// from the underlying time series store.
        /// </param>
        /// <param name="maxTemp">
        /// The minimum peak temperature in degrees Celsius required to qualify as
        /// a valid brew event.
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
        /// A task representing the asynchronous operation. The result provides information
        /// about detection, update status and the previous/new predictive value.
        /// </returns>
        Task<CoffeeWorkflowResult> RunAsync(int minutes,string topic,double maxTemp,double riseDelta,bool useSlope,double minSlopeDegPerSec,int slopeWindowSeconds,CancellationToken ct = default);
    }
}
