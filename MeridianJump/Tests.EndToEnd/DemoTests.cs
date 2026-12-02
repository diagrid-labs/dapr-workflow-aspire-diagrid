using System.Diagnostics;
using System.Net;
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
    ///     Demo 1's four activities sleep 2, 6, 3 and 2 seconds, so one after the other they cannot finish
    ///     in under 13 and all four at once cannot take more than about 6. 11 sits below the floor of the
    ///     chain and above the ceiling of a fan-out, so no machine can be slow enough to fail this and no
    ///     parallelised JumpWorkflow can pass it.
    /// </summary>
    private static readonly TimeSpan ChainFloor = TimeSpan.FromSeconds(11);

    /// <summary>
    ///     Demo 2's fan-out: four checks of 6, 4, 3 and 2 seconds plus a 1 second summary. About 7 seconds
    ///     in parallel, about 16 one after the other. 12 is clear of the first and under the second, so a
    ///     fan-out that quietly became a loop fails here.
    /// </summary>
    private static readonly TimeSpan FanOutBudget = TimeSpan.FromSeconds(12);

    /// <summary>
    ///     How long to leave a raised authorisation before deciding it never landed. The run reports RUNNING
    ///     from the moment it is scheduled, and the workflow plots the course for 2 seconds before it parks
    ///     on the event, so an event raised at once can arrive before there is anything waiting for it. An
    ///     authorisation that did land has the run COMPLETED well inside this: the approve path engages the
    ///     jump in 2 seconds and the refusal path aborts immediately.
    /// </summary>
    private static readonly TimeSpan AuthorizationSettles = TimeSpan.FromSeconds(5);

    // The strings alone cannot tell chaining from fan-out: JumpWorkflow joins them in source order and each
    // activity returns a constant, so a parallelised workflow produces a byte-identical status. The time
    // bound is what pins the chaining. Mutation: run the four activities under a Task.WhenAll, and the run
    // finishes in about 6 seconds instead of 13.
    [E2EFact]
    public async Task Demo1_chains_four_activities_in_order()
    {
        var instanceId = await app.ScheduleAsync("/jumps");
        var elapsed = Stopwatch.StartNew();
        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);
        elapsed.Stop();

        output.WriteLine($"The jump took {elapsed.Elapsed.TotalSeconds:F1} seconds (floor {ChainFloor.TotalSeconds:F0}).");

        var jump = AppFixture.Field(run, "output");
        AssertInOrder(
            AppFixture.Text(jump, "status"),
            "Course Vesper Reach-4821.3 laid in",
            "Warp core charged to 100%",
            "Sensor array aligned",
            "Jump complete");

        Assert.True(
            elapsed.Elapsed > ChainFloor,
            $"The jump took {elapsed.Elapsed.TotalSeconds:F1} seconds. Four activities one after the other take at least 13; the same four at once take about 6. Under {ChainFloor.TotalSeconds:F0} means they are no longer chained.");
    }

    // Mutation: await each check as it is scheduled instead of collecting them first, and the elapsed time
    // goes to about 16 seconds.
    [E2EFact]
    public async Task Demo2_runs_four_checks_at_once_not_one_after_another()
    {
        // Started after the POST, not before it: ScheduleAsync retries while the app finds its sidecar, and
        // that warm-up would otherwise eat the headroom under the budget.
        var instanceId = await app.ScheduleAsync("/prejump-checks");
        var elapsed = Stopwatch.StartNew();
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
        await AuthorizeAsync(instanceId, query: "");

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var jump = AppFixture.Field(run, "output");
        Assert.Equal("Approved", AppFixture.Text(jump, "outcome"));
        Assert.Contains("Ilsa Varn", AppFixture.Text(jump, "detail"), StringComparison.Ordinal);
    }

    // The two minute timeout path is deliberately not tested: too slow for CI, and the abort activity it
    // ends in is the one this refusal already exercises.
    // Mutation: ignore JumpAuthorization.Approved, and the outcome comes back "Approved".
    [E2EFact]
    public async Task Demo3_refusal_aborts_the_jump()
    {
        var instanceId = await app.ScheduleAsync("/jumps/authorized");
        await app.WaitForStatusAsync(instanceId, "RUNNING", JumpTimeout);
        await AuthorizeAsync(instanceId, query: "?approved=false");

        var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", JumpTimeout);

        var jump = AppFixture.Field(run, "output");
        Assert.Equal("Refused", AppFixture.Text(jump, "outcome"));
        Assert.Contains("refused the jump", AppFixture.Text(jump, "detail"), StringComparison.Ordinal);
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

        var jump = AppFixture.Field(run, "output");
        Assert.Equal(
            "Ensign Varga's course Vesper Reach-4821.3 laid in from Navigation",
            AppFixture.Text(jump, "course"));
    }

    /// <summary>
    ///     Raises the captain's decision, and raises it again if the run has not moved. A first attempt can
    ///     reach the instance before it parks on the event; a second one cannot, because by then the course
    ///     has been plotted. Raising twice is harmless: the endpoint answers 409 once the run has finished,
    ///     and the workflow is past its one wait either way.
    /// </summary>
    private async Task AuthorizeAsync(string instanceId, string query)
    {
        using (var first = await app.Engineering.PostAsync($"/jumps/{instanceId}/authorize{query}", content: null))
        {
            first.EnsureSuccessStatusCode();
        }

        await Task.Delay(AuthorizationSettles);

        if (await app.StatusAsync(instanceId) != "RUNNING")
        {
            return;
        }

        output.WriteLine($"The first authorisation did not take; raising it again after {AuthorizationSettles.TotalSeconds:F0} seconds.");

        using var again = await app.Engineering.PostAsync($"/jumps/{instanceId}/authorize{query}", content: null);
        if (again.StatusCode != HttpStatusCode.Conflict)
        {
            again.EnsureSuccessStatusCode();
        }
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
