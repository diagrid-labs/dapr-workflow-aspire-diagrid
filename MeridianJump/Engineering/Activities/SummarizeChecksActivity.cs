using Dapr.Workflow;
using Engineering.Models;

namespace Engineering.Activities;

public class SummarizeChecksActivity(ILogger<SummarizeChecksActivity> logger) : WorkflowActivity<SubsystemReport[], string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, SubsystemReport[] reports)
    {
        logger.LogInformation("Lieutenant Commander Okafor tallies {Count} reports for Captain Varn.", reports.Length);
        await Task.Delay(TimeSpan.FromSeconds(1));

        var ready = reports.All(r => r.Ready);
        var lines = string.Join("; ", reports.Select(r => $"{r.Subsystem}: {(r.Ready ? "ready" : "NOT READY")}"));
        var summary = ready ? $"GO for jump. {lines}" : $"NO-GO for jump. {lines}";

        logger.LogInformation("Verdict for the captain: {Summary}", summary);
        return summary;
    }
}
