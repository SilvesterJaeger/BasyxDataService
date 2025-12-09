using System.Globalization;
using System.Text;
using BasyxDataService.Interfaces;
using BasyxDataService.Models;
using BasyxDataService.Settings;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Default implementation of <see cref="ICoffeeDetectionService"/> that
    /// evaluates temperature data from an InfluxDB-backed query service
    /// to detect coffee brew events.
    /// </summary>
    /// <param name="influx">
    /// The query service used to retrieve temperature data from InfluxDB.
    /// </param>
    public sealed class CoffeeDetectionService(IInfluxQueryService influx) : ICoffeeDetectionService
    {
        /// <inheritdoc />
        public async Task<CoffeeDetectionResult> DetectBrewAsync(string topic,TimeSpan window,double maxTemp = 60.0,double riseDelta = 12.0,bool useSlope = false,double minSlopeDegPerSec = 0.5,int slopeWindowSeconds = 5,CancellationToken ct = default)
        {
            var csv = await influx.QueryTemperatureAsync(topic, window: window, ct: ct);
            var points = ParseInfluxCsv(csv); // (time, value)

            if (points.Count < 2)
                return new CoffeeDetectionResult(
                    Detected: false,
                    Reason: "Zu wenige Datenpunkte.",
                    Peak: null,
                    Delta: null);

            // Basic metrics
            var min = points.Min(p => p.Value);
            var max = points.Max(p => p.Value);
            var delta = max - min;

            // Rule 1: peak + delta
            var rule1 = max >= maxTemp && delta >= riseDelta;
            string reason = $"Peak={max:F1}°C, Min={min:F1}°C, Δ={delta:F1}°C (Grenzen: Peak≥{maxTemp}, Δ≥{riseDelta}).";

            // Optional Rule 2: slope (ΔT / Δt) over a small window
            bool rule2 = false;
            if (useSlope)
            {
                var windowTicks = TimeSpan.FromSeconds(slopeWindowSeconds).Ticks;
                for (int i = 0; i < points.Count - 1; i++)
                {
                    var t0 = points[i].TimeUtc;
                    var v0 = points[i].Value;

                    // search point >= slopeWindowSeconds later
                    var j = i + 1;
                    while (j < points.Count && (points[j].TimeUtc - t0).Ticks < windowTicks) j++;
                    if (j >= points.Count) break;

                    var dt = (points[j].TimeUtc - t0).TotalSeconds;
                    var dv = points[j].Value - v0;
                    var slope = dv / dt; // °C/s

                    if (slope >= minSlopeDegPerSec)
                    {
                        rule2 = true;
                        break;
                    }
                }

                reason += $" SlopeCheck={(rule2 ? "OK" : "nein")} (min {minSlopeDegPerSec}°C/s über {slopeWindowSeconds}s).";
            }

            var detected = useSlope ? (rule1 && rule2) : rule1;
            return new CoffeeDetectionResult(detected, reason, max, delta);
        }

        /// <summary>
        /// Parses an InfluxDB CSV response and extracts time/value pairs for temperature.
        /// Only the first non-metadata header line is used to detect column indices.
        /// </summary>
        /// <param name="csv">The raw CSV string as returned by InfluxDB.</param>
        /// <returns>
        /// A sorted list of temperature points ordered by their timestamp.
        /// </returns>
        private static List<TempPoint> ParseInfluxCsv(string csv)
        {
            var list = new List<TempPoint>();
            if (string.IsNullOrWhiteSpace(csv)) return list;

            using var sr = new StringReader(csv);
            string? line;
            string[]? headers = null;
            int idxTime = -1, idxValue = -1;

            while ((line = sr.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                if (line[0] == '#') continue; // meta lines

                var cols = SplitCsv(line);
                if (headers == null)
                {
                    headers = cols;
                    idxTime = Array.FindIndex(headers, h => h == "_time");
                    idxValue = Array.FindIndex(headers, h => h == "_value");
                    continue;
                }

                if (idxTime < 0 || idxValue < 0 || cols.Length <= Math.Max(idxTime, idxValue))
                    continue;

                // time / value
                if (!DateTimeOffset.TryParse(
                        cols[idxTime],
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal,
                        out var t))
                    continue;

                if (!double.TryParse(
                        cols[idxValue],
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var v))
                    continue;

                list.Add(new TempPoint { TimeUtc = t.ToUniversalTime(), Value = v });
            }

            // ensure ascending order
            list.Sort((a, b) => a.TimeUtc.CompareTo(b.TimeUtc));
            return list;
        }

        /// <summary>
        /// Splits a CSV line into columns. This minimal splitter does not
        /// handle quoted fields, which is sufficient for the standard
        /// InfluxDB CSV response format used here.
        /// </summary>
        /// <param name="line">The CSV line to split.</param>
        /// <returns>An array of column values.</returns>
        private static string[] SplitCsv(string line)
        {
            return line.Split(',');
        }

        /// <summary>
        /// Represents a single temperature measurement with timestamp.
        /// </summary>
        private sealed class TempPoint
        {
            /// <summary>
            /// Gets or sets the timestamp of the measurement in UTC.
            /// </summary>
            public DateTimeOffset TimeUtc { get; set; }

            /// <summary>
            /// Gets or sets the measured temperature value in degrees Celsius.
            /// </summary>
            public double Value { get; set; }
        }
    }
}
