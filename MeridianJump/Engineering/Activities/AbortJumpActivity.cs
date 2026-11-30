using Dapr.Workflow;

namespace Engineering.Activities;

public class AbortJumpActivity(ILogger<AbortJumpActivity> logger) : WorkflowActivity<string, string>
{
    public override Task<string> RunAsync(WorkflowActivityContext context, string reason)
    {
        logger.LogInformation("Jump aborted: {Reason}. The Meridian holds position and the warp core stands down.", reason);
        return Task.FromResult($"Jump aborted: {reason}");
    }
}
