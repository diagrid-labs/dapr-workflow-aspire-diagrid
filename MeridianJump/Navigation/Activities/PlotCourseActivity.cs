using Dapr.Workflow;

namespace Navigation.Activities;

// Same type name as Engineering's PlotCourseActivity on purpose: Dapr routes activities by name,
// so the workflow's target app decides which one runs. This one names Ensign Varga.
public record JumpOrder(string Destination, string Stardate);

public class PlotCourseActivity(ILogger<PlotCourseActivity> logger) : WorkflowActivity<JumpOrder, string>
{
    public override async Task<string> RunAsync(WorkflowActivityContext context, JumpOrder order)
    {
        logger.LogInformation("Navigation: Ensign Mira Varga plots a course to {Destination} for stardate {Stardate}. She double-checks it twice, because the last ensign did not.",
            order.Destination, order.Stardate);
        await Task.Delay(TimeSpan.FromSeconds(2));
        return $"Ensign Varga's course {order.Destination}-{order.Stardate} laid in from Navigation";
    }
}
