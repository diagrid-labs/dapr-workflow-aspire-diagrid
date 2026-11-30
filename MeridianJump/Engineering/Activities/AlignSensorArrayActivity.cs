using Dapr.Workflow;

namespace Engineering.Activities;

public class AlignSensorArrayActivity(ILogger<AlignSensorArrayActivity> logger) : WorkflowActivity<string, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, string coreStatus)
    {
        logger.LogInformation("Ensign Varga aligns the sensor array. {CoreStatus}, and she would like it noted that nothing is on fire.", coreStatus);
        await Task.Delay(TimeSpan.FromSeconds(3));
        return "Sensor array aligned";
    }
}
