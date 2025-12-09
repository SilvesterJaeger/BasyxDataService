namespace BasyxDataService.Models
{
    /// <summary>
    /// Represents configuration options for the temperature monitoring logic
    /// used by the data service (e.g. to detect brew cycles or trigger
    /// predictive maintenance updates).
    /// </summary>
    public sealed class MonitorSettings
    {
        /// <summary>
        /// Gets or sets a value indicating whether the monitor is enabled.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Gets or sets the interval, in seconds, at which the monitor
        /// evaluates the incoming sensor data.
        /// </summary>
        public int IntervalSeconds { get; set; } = 60;

        /// <summary>
        /// Gets or sets the time window, in minutes, of historical data
        /// that is considered during each evaluation cycle.
        /// </summary>
        public int WindowMinutes { get; set; } = 1;

        /// <summary>
        /// Gets or sets the MQTT topic (or data source identifier)
        /// from which the temperature values are read.
        /// </summary>
        public string Topic { get; set; } = "esp32/temperature";

        /// <summary>
        /// Gets or sets the maximum temperature threshold, in degrees Celsius,
        /// used by the monitor to detect abnormal or critical conditions.
        /// </summary>
        public double MaxTemp { get; set; } = 60.0;

        /// <summary>
        /// Gets or sets the minimum temperature rise, in degrees Celsius,
        /// within the configured time window that is treated as a relevant event
        /// (for example, a single brew cycle).
        /// </summary>
        public double RiseDelta { get; set; } = 12.0;

        /// <summary>
        /// Gets or sets a value indicating whether the monitor should use
        /// the temperature slope for event detection instead of, or in
        /// addition to, a simple temperature delta.
        /// </summary>
        public bool UseSlope { get; set; } = false;

        /// <summary>
        /// Gets or sets the minimum temperature slope, in degrees Celsius per second,
        /// required to classify the current trend as an event when
        /// <see cref="UseSlope"/> is enabled.
        /// </summary>
        public double MinSlopeDegPerSec { get; set; } = 0.5;

        /// <summary>
        /// Gets or sets the time window, in seconds, used to calculate the
        /// temperature slope when slope-based detection is active.
        /// </summary>
        public int SlopeWindowSeconds { get; set; } = 5;
    }
}
