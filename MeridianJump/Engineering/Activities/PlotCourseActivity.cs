using Dapr.Workflow;
using Engineering.Models;

namespace Engineering.Activities;

public class PlotCourseActivity(ILogger<PlotCourseActivity> logger) : WorkflowActivity<JumpOrder, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, JumpOrder order)
    {
        logger.LogInformation("Lieutenant Commander Okafor plots a course to {Destination} for stardate {Stardate}. The stars are cooperating, for once.",
            order.Destination, order.Stardate);
        await Task.Delay(TimeSpan.FromSeconds(2));
        return $"Course {order.Destination}-{order.Stardate} laid in";
    }
}
