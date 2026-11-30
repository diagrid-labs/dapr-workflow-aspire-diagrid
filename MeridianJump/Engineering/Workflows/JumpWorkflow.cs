using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;

namespace Engineering.Workflows;

public class JumpWorkflow : Workflow<JumpOrder, JumpResult>
{
    public override async Task<JumpResult> RunAsync(WorkflowContext context, JumpOrder order)
    {
        var logger = context.CreateReplaySafeLogger<JumpWorkflow>();
        logger.LogInformation("Jump to {Destination} ordered for stardate {Stardate}.", order.Destination, order.Stardate);

        var course = await context.CallActivityAsync<string>(nameof(PlotCourseActivity), order);
        var core = await context.CallActivityAsync<string>(nameof(ChargeWarpCoreActivity), course);
        var sensors = await context.CallActivityAsync<string>(nameof(AlignSensorArrayActivity), core);
        var engaged = await context.CallActivityAsync<string>(nameof(EngageJumpActivity), sensors);

        var status = string.Join("; ", course, core, sensors, engaged);
        return new JumpResult(order.Destination, order.Stardate, course, status);
    }
}
