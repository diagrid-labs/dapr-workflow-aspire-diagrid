using Dapr.Workflow;
using Engineering.Models;
using Engineering.Workflows;
using NSubstitute;

namespace MeridianJump.Tests;

public class RestrictedScanWorkflowTests
{
    [Fact]
    public async Task SendsTheScanToTheNavigationApp()
    {
        var order = new JumpOrder("Vesper Reach", "4821.3");
        var context = Substitute.For<WorkflowContext>();
        context.CallActivityAsync<string>(Arg.Any<string>(), Arg.Any<object?>(), Arg.Any<WorkflowTaskOptions?>())
            .Returns(call => $"{call.ArgAt<string>(0)} done");

        var result = await new RestrictedScanWorkflow().RunAsync(context, order);

        var calls = WorkflowCalls.Activities(context);

        // One call, to the activity navigation hosts but the access policy does not list.
        // The test project references both apps, so nameof reaches the Navigation type here.
        // The workflow itself cannot: Engineering has no reference to Navigation.
        var call = Assert.Single(calls);
        Assert.Equal(nameof(Navigation.Activities.ScanSectorActivity), call.Name);
        Assert.Equal(order, call.Input);
        Assert.Equal("navigation", call.Options?.TargetAppId);

        Assert.Equal("ScanSectorActivity done", result.Course);
    }
}
