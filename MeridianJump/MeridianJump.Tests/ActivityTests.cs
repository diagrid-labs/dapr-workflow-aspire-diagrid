using Engineering.Activities;
using Engineering.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeridianJump.Tests;

public class ActivityTests
{
    [Fact]
    public async Task SummarizeChecks_ReportsGoWhenEverySubsystemIsReady()
    {
        SubsystemReport[] reports = [new("Warp core", true, "ok"), new("Shields", true, "ok")];

        var summary = await new SummarizeChecksActivity(NullLogger<SummarizeChecksActivity>.Instance).RunAsync(null!, reports);

        Assert.Equal("GO for jump. Warp core: ready; Shields: ready", summary);
    }

    [Fact]
    public async Task SummarizeChecks_ReportsNoGoWhenOneSubsystemIsNotReady()
    {
        SubsystemReport[] reports = [new("Warp core", true, "ok"), new("Shields", false, "down")];

        var summary = await new SummarizeChecksActivity(NullLogger<SummarizeChecksActivity>.Instance).RunAsync(null!, reports);

        Assert.Equal("NO-GO for jump. Warp core: ready; Shields: NOT READY", summary);
    }

    [Fact]
    public async Task AbortJump_EchoesTheReason()
    {
        var result = await new AbortJumpActivity(NullLogger<AbortJumpActivity>.Instance).RunAsync(null!, "too windy");

        Assert.Equal("Jump aborted: too windy", result);
    }

    [Fact]
    public async Task NavigationPlotCourse_UsesDestinationAndStardateAndNamesTheNavigationEnsign()
    {
        var activity = new Navigation.Activities.PlotCourseActivity(NullLogger<Navigation.Activities.PlotCourseActivity>.Instance);

        var result = await activity.RunAsync(null!, new Navigation.Activities.JumpOrder("Vesper Reach", "4821.3"));

        Assert.Equal("Ensign Varga's course Vesper Reach-4821.3 laid in from Navigation", result);
    }
}
