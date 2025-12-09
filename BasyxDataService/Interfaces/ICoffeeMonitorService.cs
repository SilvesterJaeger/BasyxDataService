using System;

namespace BasyxDataService.Interfaces
{
    /// <summary>
    /// Provides control and status information for the background coffee
    /// monitoring process.
    /// </summary>
    public interface ICoffeeMonitorService
    {
        /// <summary>
        /// Gets a value indicating whether the coffee monitor is currently enabled.
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Gets the timestamp (UTC) of the last completed monitoring tick,
        /// or <c>null</c> if no run has been executed yet.
        /// </summary>
        DateTimeOffset? LastRunUtc { get; }

        /// <summary>
        /// Gets the last status message produced by the monitor
        /// (for example, whether coffee was detected or an error occurred).
        /// </summary>
        string? LastMessage { get; }

        /// <summary>
        /// Enables the coffee monitor. The background service will start
        /// processing ticks based on the configured interval.
        /// </summary>
        /// <param name="ct">A cancellation token to cancel the operation.</param>
        Task StartAsync(CancellationToken ct = default);

        /// <summary>
        /// Disables the coffee monitor. The background service loop keeps running,
        /// but no detection logic will be executed while the monitor is disabled.
        /// </summary>
        /// <param name="ct">A cancellation token to cancel the operation.</param>
        Task StopAsync(CancellationToken ct = default);
    }
}
