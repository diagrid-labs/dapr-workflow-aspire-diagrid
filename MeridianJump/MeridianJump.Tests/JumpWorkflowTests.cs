using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;
using Engineering.Workflows;
using NSubstitute;

namespace MeridianJump.Tests;

public class JumpWorkflowTests
{
    [Fact]
    public async Task RunsTheFourActivitiesInOrderAndChainsEachResultIntoTheNext()
    {
        var order = new JumpOrder("Vesper Reach", "4821.3");
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(nameof(PlotCourseActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>()).Returns("course");
        context.CallActivityAsync<string>(nameof(ChargeWarpCoreActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>()).Returns("core");
        context.CallActivityAsync<string>(nameof(AlignSensorArrayActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>()).Returns("sensors");
        context.CallActivityAsync<string>(nameof(EngageJumpActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>()).Returns("engaged");

        var result = await new JumpWorkflow().RunAsync(context, order);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [nameof(PlotCourseActivity), nameof(ChargeWarpCoreActivity), nameof(AlignSensorArrayActivity), nameof(EngageJumpActivity)],
            calls.Select(c => c.Name));
        Assert.Equal<object?[]>([order, "course", "core", "sensors"], calls.Select(c => c.Input).ToArray());
        Assert.All(calls, c => Assert.Null(c.Options));

        Assert.Equal(new JumpResult("Vesper Reach", "4821.3", "course", "course; core; sensors; engaged"), result);
    }
}
