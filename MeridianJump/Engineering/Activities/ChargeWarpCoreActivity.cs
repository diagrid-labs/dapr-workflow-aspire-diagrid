using Dapr.Workflow;

namespace Engineering.Activities;

public class ChargeWarpCoreActivity(ILogger<ChargeWarpCoreActivity> logger) : WorkflowActivity<string, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, string course)
    {
        logger.LogInformation("Commander Lindqvist brings the warp core up to full charge for '{Course}'. Please do not stand near the humming.", course);
        await Task.Delay(TimeSpan.FromSeconds(6));
        return "Warp core charged to 100%";
    }
}
