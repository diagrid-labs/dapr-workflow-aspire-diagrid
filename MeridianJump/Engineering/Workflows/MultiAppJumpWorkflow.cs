using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;

namespace Engineering.Workflows;

public class MultiAppJumpWorkflow : Workflow<JumpOrder, JumpResult>
{
    public override async Task<JumpResult> RunAsync(WorkflowContext context, JumpOrder order)
    {
        var logger = context.CreateReplaySafeLogger<MultiAppJumpWorkflow>();
        logger.LogInformation("Multi-app jump to {Destination} ordered for stardate {Stardate}.", order.Destination, order.Stardate);

        // Same activity name as Engineering's own PlotCourseActivity, but TargetAppId sends it to the navigation app.
        var navigation = new WorkflowTaskOptions(TargetAppId: "navigation");
        var course = await context.CallActivityAsync<string>(nameof(PlotCourseActivity), order, navigation);

        var core = await context.CallActivityAsync<string>(nameof(ChargeWarpCoreActivity), course);
        var sensors = await context.CallActivityAsync<string>(nameof(AlignSensorArrayActivity), core);
        var engaged = await context.CallActivityAsync<string>(nameof(EngageJumpActivity), sensors);

        var status = string.Join("; ", course, core, sensors, engaged);
        return new JumpResult(order.Destination, order.Stardate, course, status);
    }
}
