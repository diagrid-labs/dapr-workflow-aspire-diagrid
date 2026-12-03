using Dapr.Workflow;

namespace Navigation.Activities;

// Navigation hosts this activity, but the workflow access policy does not list it, so a workflow
// in Engineering that targets it is refused. See ../../../policies/navigation-activities.yaml
// and docs/demo-6-access-policies.md.
public class ScanSectorActivity(ILogger<ScanSectorActivity> logger) : WorkflowActivity<JumpOrder, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, JumpOrder order)
    {
        logger.LogInformation("Navigation: Lieutenant Idris Kane sweeps the sector around {Destination} for stardate {Stardate}.",
            order.Destination, order.Stardate);
        await Task.Delay(TimeSpan.FromSeconds(2));
        return $"Lieutenant Kane's sector sweep of {order.Destination} complete, from Navigation";
    }
}
