// Controllers/MonitorController.cs
using BasyxDataService.Settings;
using BasyxDataService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using BasyxDataService.Models;
using Microsoft.AspNetCore.Cors;
using BasyxDataService.Interfaces;


namespace BasyxDataService.Controllers
{
    
    /// <summary>
    /// Provides endpoints to start, stop and inspect the background coffee
    /// monitoring service and its current configuration.
    /// </summary>
    [EnableCors("AllowAll")]
    [ApiController]
    [Route("api/monitor")]
    [Produces("application/json")]
    public sealed class MonitorController : ControllerBase
    {
        /// <summary>
        /// Enables the coffee monitor so that the background service
        /// starts executing detection ticks according to its configured interval.
        /// </summary>
        /// <param name="mon">The coffee monitor service instance.</param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// JSON containing the <c>running</c> flag and a status <c>message</c>.
        /// </returns>
        [HttpPost("start")]
        public async Task<IActionResult> Start([FromServices] ICoffeeMonitorService mon,CancellationToken ct)
        {
            await mon.StartAsync(ct);
            return Ok(new { running = mon.IsRunning, message = "started" });
        }

        /// <summary>
        /// Disables the coffee monitor so that the background service
        /// temporarily stops executing detection ticks.
        /// </summary>
        /// <param name="mon">The coffee monitor service instance.</param>
        /// <param name="ct">Cancellation token for the HTTP request.</param>
        /// <returns>
        /// JSON containing the <c>running</c> flag and a status <c>message</c>.
        /// </returns>
        [HttpPost("stop")]
        public async Task<IActionResult> Stop([FromServices] ICoffeeMonitorService mon,CancellationToken ct)
        {
            await mon.StopAsync(ct);
            return Ok(new { running = mon.IsRunning, message = "stopped" });
        }

        /// <summary>
        /// Returns the current status of the coffee monitor, including the
        /// last execution time, last status message and the active monitor configuration.
        /// </summary>
        /// <param name="mon">The coffee monitor service instance.</param>
        /// <param name="opt">
        /// Snapshot of the current <see cref="MonitorSettings"/> used by the monitor.
        /// </param>
        /// <returns>
        /// JSON describing the monitor status and the effective configuration values.
        /// </returns>
        [HttpGet("status")]
        public IActionResult Status([FromServices] ICoffeeMonitorService mon,[FromServices] IOptionsSnapshot<MonitorSettings> opt)
        {
            var cfg = opt.Value;
            return Ok(new
            {
                running = mon.IsRunning,
                lastRunUtc = mon.LastRunUtc,
                lastMessage = mon.LastMessage,
                config = new
                {
                    cfg.IntervalSeconds,
                    cfg.WindowMinutes,
                    cfg.Topic,
                    cfg.MaxTemp,
                    cfg.RiseDelta,
                    cfg.UseSlope,
                    cfg.MinSlopeDegPerSec,
                    cfg.SlopeWindowSeconds
                }
            });
        }
    }
}
