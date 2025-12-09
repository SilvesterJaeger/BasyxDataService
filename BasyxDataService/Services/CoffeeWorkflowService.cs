using BasyxDataService.Interfaces;
using BasyxDataService.Models;
using Microsoft.Extensions.Options;


namespace BasyxDataService.Services
{
    /// <summary>
    /// Default implementation of <see cref="ICoffeeWorkflowService"/> that
    /// combines the coffee detection logic with updates to a predictive
    /// maintenance property in an AAS submodel.
    /// </summary>
    /// <param name="detector">
    /// Service responsible for detecting coffee brew events based on temperature data.
    /// </param>
    /// <param name="aas">
    /// Client used to read and write properties in the AAS repository.
    /// </param>
    /// <param name="tokenSvc">
    /// Service used to acquire access tokens for authenticated AAS access.
    /// </param>
    /// <param name="opt">
    /// Predictive settings specifying target submodel, property path and clamping behavior.
    /// </param>
    public sealed class CoffeeWorkflowService(ICoffeeDetectionService detector,IAasClient aas,IKeycloakTokenService tokenSvc,IOptions<PredictiveSettings> opt) : ICoffeeWorkflowService
    {
        private readonly PredictiveSettings _cfg = opt.Value;

        /// <inheritdoc />
        public async Task<CoffeeWorkflowResult> RunAsync(int minutes,string topic,double maxTemp,double riseDelta,bool useSlope,double minSlopeDegPerSec,int slopeWindowSeconds,CancellationToken ct = default)
        {
            // 1) Detect coffee brew
            var det = await detector.DetectBrewAsync(
                topic: topic,
                window: TimeSpan.FromMinutes(minutes),
                maxTemp: maxTemp,
                riseDelta: riseDelta,
                useSlope: useSlope,
                minSlopeDegPerSec: minSlopeDegPerSec,
                slopeWindowSeconds: slopeWindowSeconds,
                ct: ct);

            if (!det.Detected)
                return new(
                    Detected: false,
                    Updated: false,
                    PreviousValue: null,
                    NewValue: null,
                    Reason: det.Reason ?? "no brew detected");

            // 2) Acquire token & read current property value
            var token = await tokenSvc.GetAccessTokenAsync(ct);
            var current = await aas.GetPropertyDoubleAsync(
                _cfg.SubmodelId,
                _cfg.PropertyPath,
                token,
                ct);

            if (current is null)
            {
                return new(
                    Detected: true,
                    Updated: false,
                    PreviousValue: null,
                    NewValue: null,
                    Reason: "AAS property not found or not numeric");
            }

            // 3) Decrement predictive value
            var next = current.Value - 1.0;
            if (_cfg.ClampAtZero && next < 0)
                next = 0;

            // 4) Write back to AAS
            var ok = await aas.SetPropertyDoubleAsync(
                _cfg.SubmodelId,
                _cfg.PropertyPath,
                next,
                token,
                ct);

            return new(
                Detected: true,
                Updated: ok,
                PreviousValue: current,
                NewValue: ok ? next : null,
                Reason: ok ? null : "write failed");
        }
    }
}
