using System.Diagnostics;
using Aspire.Hosting.ApplicationModel;
using MeridianJump.AppHost;

namespace MeridianJump.Tests.EndToEnd;

/// <summary>
///     Demo 4: a jump is started, the engineering app is stopped while the warp core is charging, the app is
///     started again, and the same run finishes. <c>docs/demo-4-crash-and-recover.md</c> is what the
///     presenter claims on stage; this is what defends it.
///     <para>
///         Two claims, and they are not the same claim. <b>Durability</b>: the run outlives the process,
///         because its state is in the state store (<c>Resources/statestore.yaml</c>, Redis) and not in the
///         app. <b>At least once</b>: the activity that was in flight when the app died has no recorded
///         result, so it runs a second time, while the activity that had already finished does not. The
///         first is visible over HTTP. The second is only visible in the logs, which is why this test reads
///         them.
///     </para>
///     <para>
///         The whole difficulty is <i>when</i> to stop. The demo document is explicit: stop before
///         ChargeWarpCore has started and PlotCourse runs again, which destroys the proof that completed
///         work is not repeated. So the stop is not timed, it is cued. The watch is opened before the jump
///         is scheduled and the warp core line is waited for; that line is written at the top of
///         ChargeWarpCore, so by the time it appears PlotCourse's result is recorded and there are about six
///         seconds of charging left to stop inside. In the hand run behind the document, a stop 3.5 seconds
///         after that line was still comfortably inside the window.
///     </para>
/// </summary>
[Collection(DemoCollection.Name)]
public class CrashAndRecoverTests(AppFixture app, ITestOutputHelper output)
{
    private const string Engineering = DemoWiring.EngineeringAppId;

    /// <summary>
    ///     The cue. <c>ChargeWarpCoreActivity</c> logs this before it starts its six second charge, so it
    ///     marks the start of the window the stop has to land in, and it cannot appear before PlotCourse's
    ///     result has been recorded: the course it names is PlotCourse's return value.
    /// </summary>
    private const string WarpCoreLine = "brings the warp core up";

    /// <summary>
    ///     <c>PlotCourseActivity</c>'s line. The proof is that it appears once across the restart. Matching
    ///     on the officer rather than the whole sentence keeps engineering's line apart from navigation's,
    ///     which is Ensign Varga's and is not written by this app anyway.
    /// </summary>
    private const string PlotCourseLine = "Okafor plots a course";

    /// <summary>
    ///     How long the jump is given to reach the warp core. Generous: this is a wait for a cue, not a
    ///     measurement, and nothing is being asserted about how long it took to get there.
    /// </summary>
    private static readonly TimeSpan WarpCoreCue = TimeSpan.FromSeconds(60);

    /// <summary>How long a stop or a start is given to take effect.</summary>
    private static readonly TimeSpan ResourceSettles = TimeSpan.FromSeconds(90);

    /// <summary>
    ///     How long the run is given to finish once the app is back. The hand runs completed 10 to 15
    ///     seconds after the restart; this is bounded so a run that never recovers fails rather than hangs.
    /// </summary>
    private static readonly TimeSpan RecoveryTimeout = TimeSpan.FromSeconds(90);

    /// <summary>How long the app is left dead, so the stop is unambiguously a stop and not a blip.</summary>
    private static readonly TimeSpan DeadTime = TimeSpan.FromSeconds(3);

    // Mutation: point statestore.yaml at an in-memory store, or run the activities without a durable
    // backend, and the restarted app has no run to resume -- the instance id 404s instead of completing.
    [E2EFact]
    public async Task Demo4_the_same_run_completes_after_the_app_restarts()
    {
        // Opened before the jump, because a watch reads from where it was opened and the proof includes
        // lines written before the app was stopped.
        var logs = app.WatchLogs(Engineering);

        var instanceId = await app.ScheduleAsync("/jumps");
        var sinceSchedule = Stopwatch.StartNew();

        Assert.True(
            await logs.WaitForAsync(WarpCoreLine, WarpCoreCue),
            $"'{WarpCoreLine}' never appeared in engineering's output within {WarpCoreCue.TotalSeconds:F0} seconds of scheduling jump '{instanceId}'. Without that cue there is no way to stop the app inside ChargeWarpCore, so the test stops here rather than stopping at a time that would prove nothing.");

        output.WriteLine(
            $"The warp core cue arrived {sinceSchedule.Elapsed.TotalSeconds:F1} seconds after the POST. ChargeWarpCore charges for about 6 seconds from there, and that is the window the stop has to land in.");

        try
        {
            await StopEngineeringAsync();
            // The app is gone and the workflow is not. Nothing is polled during the gap: the HTTP API is
            // the app, so a poll here only measures a refused connection.
            await Task.Delay(DeadTime);
            await StartEngineeringAsync();

            // The durability claim. The same instance id, no second POST: the run the stopped process was
            // in the middle of is the run that finishes.
            var run = await app.WaitForStatusAsync(instanceId, "COMPLETED", RecoveryTimeout);
            Assert.Equal(instanceId, AppFixture.Text(run, "instanceId"));

            // A sanity check on the output rather than a proof. Every activity returns a constant, so this
            // string would read the same if the whole workflow had been run again from the start.
            var jump = AppFixture.Field(run, "output");
            Assert.Contains("Jump complete", AppFixture.Text(jump, "status"), StringComparison.Ordinal);

            AssertTheInterruptedActivityRanAgain(logs);
        }
        finally
        {
            // One AppHost is shared by the whole collection. A failure anywhere above would otherwise leave
            // engineering stopped for every test that runs after this one, turning one red test into five.
            await RestoreEngineeringAsync();
        }
    }

    /// <summary>
    ///     The at-least-once claim, read from the console output the demo reads it from.
    ///     <para>
    ///         The order of the two assertions is deliberate. The warp core one has to come first because it
    ///         is also the canary: the sink collects from the AppHost's logging pipeline, and if a restarted
    ///         resource ever stopped feeding it, every line after the restart would be missing and
    ///         "PlotCourse appears once" would pass for the wrong reason. A missing stream fails on the warp
    ///         core count instead, so the second assertion only ever runs against a stream that is known to
    ///         have survived the restart.
    ///     </para>
    /// </summary>
    private void AssertTheInterruptedActivityRanAgain(LogWatch logs)
    {
        var warpCore = Count(logs, WarpCoreLine);
        var plotCourse = Count(logs, PlotCourseLine);

        output.WriteLine($"Across the restart: {plotCourse} course line(s), {warpCore} warp core line(s).");

        Assert.True(
            warpCore >= 2,
            $"ChargeWarpCore logged {warpCore} time(s). It was in flight when the app was stopped, so it has no recorded result and has to run again -- that repeat is the at-least-once point the demo makes. One line means the stop landed outside the charge, most likely after it, and this run proves nothing about repeated work. Engineering's output since the jump was scheduled:{Environment.NewLine}{string.Join(Environment.NewLine, logs.Lines)}");

        Assert.True(
            plotCourse == 1,
            $"PlotCourse logged {plotCourse} time(s), and the whole point of stopping during the warp core charge is that it logs exactly once. More than one means completed work was repeated. Engineering's output since the jump was scheduled:{Environment.NewLine}{string.Join(Environment.NewLine, logs.Lines)}");
    }

    private static int Count(LogWatch logs, string fragment)
        => logs.Lines.Count(line => line.Contains(fragment, StringComparison.Ordinal));

    private async Task StopEngineeringAsync()
    {
        using var cts = new CancellationTokenSource(ResourceSettles);

        var result = await app.App.ResourceCommands.ExecuteCommandAsync(
            Engineering, KnownResourceCommands.StopCommand, cts.Token);
        Assert.True(result.Success, $"Stopping '{Engineering}' failed: {result.Message}");

        var state = await app.App.ResourceNotifications.WaitForResourceAsync(
            Engineering, KnownResourceStates.TerminalStates, cts.Token);
        output.WriteLine($"Stopped engineering mid-charge; it is {state}.");
    }

    private async Task StartEngineeringAsync()
    {
        using var cts = new CancellationTokenSource(ResourceSettles);

        var result = await app.App.ResourceCommands.ExecuteCommandAsync(
            Engineering, KnownResourceCommands.StartCommand, cts.Token);
        Assert.True(result.Success, $"Starting '{Engineering}' failed: {result.Message}");

        // WaitOnResourceUnavailable, not StopOnResourceUnavailable: the resource is in a terminal state at
        // the moment this is called, and a wait that stops on one would give up on the state it was just
        // asked to recover from. The cancellation token is the bound instead.
        await app.App.ResourceNotifications.WaitForResourceHealthyAsync(
            Engineering, WaitBehavior.WaitOnResourceUnavailable, cts.Token);

        // The restarted resource is expected on the port it already had, but the client is only cheap to
        // rebuild, so it is rebuilt rather than assumed.
        app.RefreshEngineering();

        output.WriteLine("engineering is healthy again.");
    }

    /// <summary>
    ///     Leaves the collection with an app to drive. Idempotent and quiet: on the happy path the health
    ///     probe returns from the current snapshot and nothing else happens, and a failure to restart is
    ///     reported rather than thrown, so it cannot replace the real failure with itself.
    /// </summary>
    private async Task RestoreEngineeringAsync()
    {
        try
        {
            using var probe = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await app.App.ResourceNotifications.WaitForResourceHealthyAsync(
                Engineering, WaitBehavior.WaitOnResourceUnavailable, probe.Token);
            return;
        }
        catch (Exception ex)
        {
            output.WriteLine($"engineering is not healthy at the end of this test ({ex.Message}); starting it so the rest of the collection has an app to drive.");
        }

        try
        {
            await StartEngineeringAsync();
        }
        catch (Exception ex)
        {
            output.WriteLine($"engineering could not be restarted: {ex.Message}. Every later test in this collection will fail.");
        }
    }
}
