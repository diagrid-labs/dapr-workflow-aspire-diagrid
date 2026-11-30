using Dapr.Workflow;
using Engineering.Models;

namespace Engineering.Activities;

public class RequestAuthorizationActivity(ILogger<RequestAuthorizationActivity> logger) : WorkflowActivity<JumpOrder, string>
{
    public override Task<string> RunAsync(WorkflowActivityContext context, JumpOrder order)
    {
        logger.LogInformation("Commander Lindqvist asks Captain Varn to authorise the jump to {Destination}. The bridge waits for the word.", order.Destination);
        return Task.FromResult("Authorisation requested");
    }
}
