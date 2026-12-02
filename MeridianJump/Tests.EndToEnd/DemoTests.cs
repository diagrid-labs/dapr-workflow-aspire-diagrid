using System.Diagnostics;
using Xunit.Abstractions;

namespace MeridianJump.Tests.EndToEnd;

/// <summary>
///     Drives the demos the way the presenter does on the night: the routes and the jump order in the
///     <c>http/</c> files, over real HTTP, against the AppHost the fixture started with USE_DIAGRID off.
///     The strings asserted here are the ones <c>docs/demo-*.md</c> tells the audience to look for.
/// </summary>
[Collection(DemoCollection.Name)]
public class DemoTests(AppFixture app, ITestOutputHelper output)
{
    /// <summary>
    ///     Demo 1 is about 14 seconds of activities. Room for a cold start on top, bounded so a hung run
    ///     fails rather than sits there.
    /// </summary>
    private static readonly TimeSpan JumpTimeout = TimeSpan.FromSeconds(90);

    /// <summary>
    ///     Demo 2's fan-out: four checks of 6, 4, 3 and 2 seconds plus a 1 second summary. About 7 seconds
    ///     in parallel, about 16 one after the other. 12 is clear of the first and under the second, so a
    ///     fan-out that quietly became a loop fails here.
    /// </summary>
    private static readonly TimeSpan FanOutBudget = TimeSpan.FromSeconds(12);

    /// <summary>
    ///     Demo 3 plots the course (2 seconds) before it parks on the external event. The run reports
    ///     RUNNING from the moment it is scheduled, so RUNNING alone does not mean "waiting"; give the plot
    ///     time to finish before raising the event.
    /// </summary>
    private static readonly TimeSpan ParkDelay = TimeSpan.FromSeconds(4);

    // Mutation: swap two CallActivityAsync lines in JumpWorkflow, or drop one, and the order below fails.
    [E2EFact]
    public async Task Demo1_chains_four_activities_in_order()
    {
        var instanceId = await app.ScheduleAsync("/jumps");

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var output = AppFixture.Field(run, "output");
        AssertInOrder(
            AppFixture.Text(output, "status"),
            "Course Vesper Reach-4821.3 laid in",
            "Warp core charged to 100%",
            "Sensor array aligned",
            "Jump complete");
    }

    // Mutation: await each check as it is scheduled instead of collecting them first, and the elapsed time
    // goes to about 16 seconds.
    [E2EFact]
    public async Task Demo2_runs_four_checks_at_once_not_one_after_another()
    {
        var elapsed = Stopwatch.StartNew();
        var instanceId = await app.ScheduleAsync("/prejump-checks");
        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);
        elapsed.Stop();

        // Printed on a pass as well as a failure: the margin to the budget is the only sign that the
        // fan-out is drifting, and a run that squeaked under 12 seconds is worth seeing.
        output.WriteLine($"The pre-jump checks took {elapsed.Elapsed.TotalSeconds:F1} seconds (budget {FanOutBudget.TotalSeconds:F0}).");

        var summary = AppFixture.Field(run, "output").GetString() ?? "(no output)";
        Assert.StartsWith("GO for jump.", summary, StringComparison.Ordinal);
        // The four names CheckSubsystemActivity reports under, as docs/demo-2-fan-out.md describes them.
        foreach (var subsystem in new[] { "Warp core", "Life support", "Shields", "Sensor array" })
        {
            Assert.Contains(subsystem, summary, StringComparison.Ordinal);
        }

        Assert.True(
            elapsed.Elapsed < FanOutBudget,
            $"The pre-jump checks took {elapsed.Elapsed.TotalSeconds:F1} seconds. In parallel they take about 7; one after the other, about 16. Over {FanOutBudget.TotalSeconds:F0} means they are no longer running at once.");
    }

    // Mutation: return the approved result without reading the event, and the officer's name disappears.
    [E2EFact]
    public async Task Demo3_approval_completes_the_jump()
    {
        var instanceId = await app.ScheduleAsync("/jumps/authorized");
        await app.WaitForStatusAsync(instanceId, "RUNNING", JumpTimeout);
        await Task.Delay(ParkDelay);

        using var response = await app.Engineering.PostAsync($"/jumps/{instanceId}/authorize", content: null);
        response.EnsureSuccessStatusCode();

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var output = AppFixture.Field(run, "output");
        Assert.Equal("Approved", AppFixture.Text(output, "outcome"));
        Assert.Contains("Ilsa Varn", AppFixture.Text(output, "detail"), StringComparison.Ordinal);
    }

    // The two minute timeout path is deliberately not tested: too slow for CI, and the abort activity it
    // ends in is the one this refusal already exercises.
    // Mutation: ignore JumpAuthorization.Approved, and the outcome comes back "Approved".
    [E2EFact]
    public async Task Demo3_refusal_aborts_the_jump()
    {
        var instanceId = await app.ScheduleAsync("/jumps/authorized");
        await app.WaitForStatusAsync(instanceId, "RUNNING", JumpTimeout);
        await Task.Delay(ParkDelay);

        using var response = await app.Engineering.PostAsync($"/jumps/{instanceId}/authorize?approved=false", content: null);
        response.EnsureSuccessStatusCode();

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var output = AppFixture.Field(run, "output");
        Assert.Equal("Refused", AppFixture.Text(output, "outcome"));
        Assert.Contains("refused the jump", AppFixture.Text(output, "detail"), StringComparison.Ordinal);
    }

    // Ensign Varga works in navigation and Lieutenant Commander Okafor in engineering, so the name in the
    // course field says which app ran the activity.
    // Mutation: drop the TargetAppId from the WorkflowTaskOptions, and engineering's own PlotCourseActivity
    // answers with Okafor's course instead.
    [E2EFact]
    public async Task Demo5_runs_the_first_activity_in_the_navigation_app()
    {
        var instanceId = await app.ScheduleAsync("/jumps/multi-app");

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var output = AppFixture.Field(run, "output");
        Assert.Equal(
            "Ensign Varga's course Vesper Reach-4821.3 laid in from Navigation",
            AppFixture.Text(output, "course"));
    }

    /// <param name="expected">The fragments, in the order they have to appear in <paramref name="text" />.</param>
    private static void AssertInOrder(string text, params string[] expected)
    {
        var previous = -1;
        foreach (var fragment in expected)
        {
            var at = text.IndexOf(fragment, previous + 1, StringComparison.Ordinal);
            Assert.True(at > previous, $"'{fragment}' is missing from, or out of order in, '{text}'.");
            previous = at;
        }
    }
}
