using System.Diagnostics;

using OpenTelemetry.Trace;

namespace ServiceDefaults.Telemetry
{
    /// <summary>
    /// Skips the database queries that do not belong to any request or message.
    /// Otherwise the outbox, which is polled twice a second, would hide everything else
    /// </summary>
    public class BackgroundQuerySampler : Sampler
    {
        public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
        {
            bool isBackgroundQuery = samplingParameters.ParentContext.TraceId == default
                && samplingParameters.Kind == ActivityKind.Client;

            return new SamplingResult(isBackgroundQuery ? SamplingDecision.Drop : SamplingDecision.RecordAndSample);
        }
    }
}
