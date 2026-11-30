using Dapr.Workflow;
using Engineering.Models;

namespace Engineering.Activities;

public class CheckSubsystemActivity(ILogger<CheckSubsystemActivity> logger) : WorkflowActivity<string, SubsystemReport>
{
    public const string WarpCore = "Warp core";
    public const string LifeSupport = "Life support";
    public const string Shields = "Shields";
    public const string SensorArray = "Sensor array";

    // Deliberately different durations, so the log shows the checks overlapping.
    public override async Task<SubsystemReport> RunAsync(WorkflowActivityContext context, string subsystem)
    {
        var (seconds, detail) = subsystem switch
        {
            WarpCore => (6, "containment steady, coils in tune"),
            LifeSupport => (3, "air is breathable, the plants are thriving"),
            Shields => (4, "all emitters at full strength"),
            SensorArray => (2, "calibrated, Ensign Varga has stopped squinting"),
            _ => (3, "nothing unusual")
        };

        logger.LogInformation("{Subsystem} check begins. The crew expects this to take about {Seconds} seconds.", subsystem, seconds);
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        logger.LogInformation("{Subsystem} check done: {Detail}.", subsystem, detail);
        return new SubsystemReport(subsystem, true, detail);
    }
}
