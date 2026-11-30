using Dapr.Workflow;

namespace Engineering.Activities;

public class EngageJumpActivity(ILogger<EngageJumpActivity> logger) : WorkflowActivity<string, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, string sensorStatus)
    {
        logger.LogInformation("Captain Varn says the word. {SensorStatus}. The Meridian leaves the dark behind and jumps.", sensorStatus);
        await Task.Delay(TimeSpan.FromSeconds(2));
        return "Jump complete";
    }
}
