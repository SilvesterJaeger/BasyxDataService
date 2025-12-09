using System.Threading.Channels;
using BasyxDataService.Settings;
using BasyxDataService.Models;
using BasyxDataService.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BasyxDataService.Services
{
    /// <summary>
    /// Background service that periodically checks for coffee brew events using
    /// an injected workflow service and configuration from <see cref="MonitorSettings"/>.
    /// </summary>
    public sealed class CoffeeMonitorService : BackgroundService, ICoffeeMonitorService
    {
        private readonly ILogger<CoffeeMonitorService> _log;
        private readonly ICoffeeWorkflowService _workflow;
        private readonly IOptionsMonitor<MonitorSettings> _opt;

        private readonly SemaphoreSlim _gate = new(1, 1);
        private volatile bool _enabled;
        private volatile bool _running;
        private PeriodicTimer? _timer;

        /// <summary>
        /// Initializes a new instance of the <see cref="CoffeeMonitorService"/> class.
        /// </summary>
        /// <param name="log">The logger used to write diagnostic information.</param>
        /// <param name="workflow">
        /// The workflow service that encapsulates the detection logic and update of
        /// predictive maintenance values.
        /// </param>
        /// <param name="opt">
        /// The monitor settings providing interval, topic and detection thresholds.
        /// </param>
        public CoffeeMonitorService(ILogger<CoffeeMonitorService> log,ICoffeeWorkflowService workflow,IOptionsMonitor<MonitorSettings> opt)
        {
            _log = log;
            _workflow = workflow;
            _opt = opt;
            _enabled = opt.CurrentValue.Enabled;
        }

        /// <inheritdoc />
        public bool IsRunning => _enabled;

        /// <inheritdoc />
        public DateTimeOffset? LastRunUtc { get; private set; }

        /// <inheritdoc />
        public string? LastMessage { get; private set; }

        /// <inheritdoc />
        public new async Task StartAsync(CancellationToken ct = default)
        {
            _enabled = true;
            _log.LogInformation("Coffee monitor enabled.");
            await Task.CompletedTask;
        }

        /// <inheritdoc />
        public new async Task StopAsync(CancellationToken ct = default)
        {
            _enabled = false;
            _log.LogInformation("Coffee monitor disabled.");
            await Task.CompletedTask;
        }

        /// <summary>
        /// Main background loop that periodically triggers the coffee detection workflow
        /// according to the configured interval and detection settings.
        /// </summary>
        /// <param name="stoppingToken">
        /// Token that signals when the host is shutting down.
        /// </param>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var interval = Math.Max(1, _opt.CurrentValue.IntervalSeconds);
                _timer ??= new PeriodicTimer(TimeSpan.FromSeconds(interval));

                try
                {
                    // wait for next tick
                    await _timer.WaitForNextTickAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (!_enabled) continue;

                // prevent overlapping executions
                if (!await _gate.WaitAsync(0, stoppingToken)) continue;

                _running = true;
                try
                {
                    var cfg = _opt.CurrentValue;
                    var res = await _workflow.RunAsync(
                        minutes: cfg.WindowMinutes,
                        topic: cfg.Topic,
                        maxTemp: cfg.MaxTemp,
                        riseDelta: cfg.RiseDelta,
                        useSlope: cfg.UseSlope,
                        minSlopeDegPerSec: cfg.MinSlopeDegPerSec,
                        slopeWindowSeconds: cfg.SlopeWindowSeconds,
                        ct: stoppingToken);

                    LastRunUtc = DateTimeOffset.UtcNow;
                    LastMessage = res.Detected
                        ? (res.Updated
                            ? $"coffee detected; RUL {res.PreviousValue} -> {res.NewValue}"
                            : $"coffee detected; update failed: {res.Reason}")
                        : "no coffee";

                    _log.LogInformation("Monitor tick: {msg}", LastMessage);
                }
                catch (Exception ex)
                {
                    LastRunUtc = DateTimeOffset.UtcNow;
                    LastMessage = $"error: {ex.Message}";
                    _log.LogError(ex, "Monitor tick failed");
                }
                finally
                {
                    _running = false;
                    _gate.Release();
                }
            }
        }
    }
}
