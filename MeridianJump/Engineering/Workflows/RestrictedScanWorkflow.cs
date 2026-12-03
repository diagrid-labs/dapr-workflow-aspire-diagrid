using Dapr.Workflow;
using Engineering.Models;

namespace Engineering.Workflows;

// Demo 6. The same cross-app call demo 5 makes, aimed at a different activity in navigation.
// The workflow access policy lets engineering schedule PlotCourseActivity there and nothing else,
// so this run is refused. Nothing catches it on purpose: the failure is the demonstration.
public class RestrictedScanWorkflow : Workflow<JumpOrder, JumpResult>
{
    // A string literal, not nameof: Engineering has no reference to Navigation, which is the
    // point of TargetAppId. The name is all Dapr routes on.
    private const string ScanSectorActivity = "ScanSectorActivity";

    public override async Task<JumpResult> RunAsync(WorkflowContext context, JumpOrder order)
    {
        var logger = context.CreateReplaySafeLogger<RestrictedScanWorkflow>();
        logger.LogInformation("Sector scan of {Destination} requested for stardate {Stardate}, from the navigation app's activity.",
            order.Destination, order.Stardate);

        var navigation = new WorkflowTaskOptions(TargetAppId: "navigation");
        var scan = await context.CallActivityAsync<string>(ScanSectorActivity, order, navigation);

        // Course is the field demo 5 proves itself with, so it carries the scan; Status says what
        // the run did. Neither is ever read: the policy refuses the call above and the run fails.
        return new JumpResult(order.Destination, order.Stardate, scan, $"Sector scan complete: {scan}");
    }
}
