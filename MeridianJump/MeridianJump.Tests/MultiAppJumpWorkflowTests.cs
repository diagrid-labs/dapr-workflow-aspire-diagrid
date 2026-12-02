using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;
using Engineering.Workflows;
using NSubstitute;

namespace MeridianJump.Tests;

public class MultiAppJumpWorkflowTests
{
    [Fact]
    public async Task SendsOnlyPlotCourseToTheNavigationAppAndKeepsTheRestInEngineering()
    {
        var order = new JumpOrder("Vesper Reach", "4821.3");
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => $"{call.ArgAt<string>(0)} done");

        var result = await new MultiAppJumpWorkflow().RunAsync(context, order);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [nameof(PlotCourseActivity), nameof(ChargeWarpCoreActivity), nameof(AlignSensorArrayActivity), nameof(EngageJumpActivity)],
            calls.Select(c => c.Name));
        Assert.Equal<object?[]>(
            [order, "PlotCourseActivity done", "ChargeWarpCoreActivity done", "AlignSensorArrayActivity done"],
            calls.Select(c => c.Input).ToArray());

        Assert.Equal("navigation", calls[0].Options?.TargetAppId);
        Assert.All(calls.Skip(1), c => Assert.Null(c.Options?.TargetAppId));

        Assert.Equal("PlotCourseActivity done", result.Course);
        Assert.Equal(
            "PlotCourseActivity done; ChargeWarpCoreActivity done; AlignSensorArrayActivity done; EngageJumpActivity done",
            result.Status);
    }
}
