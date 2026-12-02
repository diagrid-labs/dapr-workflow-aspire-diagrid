using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;
using Engineering.Workflows;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MeridianJump.Tests;

public class AuthorizedJumpWorkflowTests
{
    private static readonly JumpOrder Order = new("Vesper Reach", "4821.3");

    private static WorkflowContext ContextWith(Action<WorkflowContext> waitForEvent)
    {
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => $"{call.ArgAt<string>(0)} done");
        waitForEvent(context);
        return context;
    }

    [Fact]
    public async Task Approved_PlotsRequestsAuthorizationWaitsThenEngages()
    {
        var context = ContextWith(c => c
            .WaitForExternalEventAsync<JumpAuthorization>(AuthorizedJumpWorkflow.EventName, AuthorizedJumpWorkflow.AuthorizationTimeout)
            .Returns(new JumpAuthorization("Ilsa Varn", "", true)));

        var result = await new AuthorizedJumpWorkflow().RunAsync(context, Order);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [nameof(PlotCourseActivity), nameof(RequestAuthorizationActivity), nameof(EngageJumpActivity)],
            calls.Select(c => c.Name));
        Assert.Equal<object?[]>([Order, Order, "Authorisation granted for the jump"], calls.Select(c => c.Input).ToArray());

        Assert.Equal("Approved", result.Outcome);
        Assert.Equal("PlotCourseActivity done", result.Course);
        Assert.Equal("EngageJumpActivity done, authorised by Captain Ilsa Varn", result.Detail);
        await context.Received(1).WaitForExternalEventAsync<JumpAuthorization>("JumpAuthorized", TimeSpan.FromMinutes(2));
    }

    [Fact]
    public async Task Refused_AbortsWithTheOfficersNameAndNeverEngages()
    {
        var context = ContextWith(c => c
            .WaitForExternalEventAsync<JumpAuthorization>(Arg.Any<string>(), Arg.Any<TimeSpan>())
            .Returns(new JumpAuthorization("Ilsa Varn", "", false)));

        var result = await new AuthorizedJumpWorkflow().RunAsync(context, Order);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [nameof(PlotCourseActivity), nameof(RequestAuthorizationActivity), nameof(AbortJumpActivity)],
            calls.Select(c => c.Name));
        Assert.Equal("Captain Ilsa Varn refused the jump", calls[2].Input);
        Assert.Equal("Refused", result.Outcome);
        Assert.Equal("AbortJumpActivity done", result.Detail);
    }

    [Fact]
    public async Task NoAnswerInTime_AbortsAndReportsTimedOut()
    {
        var context = ContextWith(c => c
            .WaitForExternalEventAsync<JumpAuthorization>(Arg.Any<string>(), Arg.Any<TimeSpan>())
            .ThrowsAsync(new TimeoutException()));

        var result = await new AuthorizedJumpWorkflow().RunAsync(context, Order);

        var calls = WorkflowCalls.Activities(context);
        Assert.Equal(
            [nameof(PlotCourseActivity), nameof(RequestAuthorizationActivity), nameof(AbortJumpActivity)],
            calls.Select(c => c.Name));
        Assert.Equal("no authorisation arrived in time", calls[2].Input);
        Assert.Equal("TimedOut", result.Outcome);
    }

    [Fact]
    public void TheCommittedTimeoutIsTwoMinutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(2), AuthorizedJumpWorkflow.AuthorizationTimeout);
    }
}
