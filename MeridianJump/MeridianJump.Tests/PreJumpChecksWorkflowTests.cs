using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;
using Engineering.Workflows;
using NSubstitute;

namespace MeridianJump.Tests;

public class PreJumpChecksWorkflowTests
{
    [Fact]
    public async Task FansOutOneCheckPerSubsystemThenSummarizesTheReportsInOrder()
    {
        var order = new JumpOrder("Vesper Reach", "4821.3");
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<SubsystemReport>(nameof(CheckSubsystemActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => new SubsystemReport((string)call.ArgAt<object?>(1)!, true, "fine"));
        context.CallActivityAsync<string>(nameof(SummarizeChecksActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns("GO");

        var result = await new PreJumpChecksWorkflow().RunAsync(context, order);

        Assert.Equal("GO", result);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [.. Enumerable.Repeat(nameof(CheckSubsystemActivity), 4), nameof(SummarizeChecksActivity)],
            calls.Select(c => c.Name));
        Assert.Equal(
            [CheckSubsystemActivity.WarpCore, CheckSubsystemActivity.LifeSupport, CheckSubsystemActivity.Shields, CheckSubsystemActivity.SensorArray],
            calls.Take(4).Select(c => (string)c.Input!));

        var reports = Assert.IsType<SubsystemReport[]>(calls[4].Input);
        Assert.Equal(
            [CheckSubsystemActivity.WarpCore, CheckSubsystemActivity.LifeSupport, CheckSubsystemActivity.Shields, CheckSubsystemActivity.SensorArray],
            reports.Select(r => r.Subsystem));
    }

    [Fact]
    public async Task SchedulesAllFourChecksBeforeAnyOfThemHasFinished()
    {
        // The fan-out: no check may be awaited before the others are scheduled.
        var order = new JumpOrder("Vesper Reach", "4821.3");
        var gate = new TaskCompletionSource<SubsystemReport>();
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<SubsystemReport>(nameof(CheckSubsystemActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(_ => gate.Task);
        context.CallActivityAsync<string>(nameof(SummarizeChecksActivity), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns("GO");

        var run = new PreJumpChecksWorkflow().RunAsync(context, order);

        Assert.False(run.IsCompleted);
        Assert.Equal(4, WorkflowCalls.Activities(context).Count(c => c.Name == nameof(CheckSubsystemActivity)));
        Assert.DoesNotContain(WorkflowCalls.Activities(context), c => c.Name == nameof(SummarizeChecksActivity));

        gate.SetResult(new SubsystemReport("any", true, "fine"));
        Assert.Equal("GO", await run);
    }
}
