# Demo 4: crash and recover

You start a jump, kill the app while the warp core is charging, start it again, and the jump finishes. The workflow state lives in Diagrid, not in the app, so a dead app does not lose the run.

Everything below was run by hand on Windows with Aspire 17 and the `meridian-jump` Diagrid project. Timings are from those runs.

## Before you go on stage

1. `cd MeridianJump/AppHost` and run `aspire run`.
2. Open the dashboard URL it prints. Find the `engineering` row. Leave `engineering-diagrid-proxy` alone.
3. Open a second terminal. Check the `engineering` row shows `Running` and has the `http://localhost:5301` link.
4. Have the `engineering` console logs visible, either in the dashboard or with `aspire logs engineering -t -f -n 1` in the second terminal. Use the second terminal option if you can. See "Logs" below for why.

## The procedure

1. Start a jump:

   ```bash
   curl -X POST localhost:5301/jumps -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Copy the `instanceId` from the response.

2. Watch the `engineering` logs. Wait until you see the line starting `Commander Lindqvist brings the warp core up`. That line appears about 2 seconds after the POST and means the 6 second ChargeWarpCore activity is running.
3. Click the stop button (the filled square) on the `engineering` row in the dashboard. The state changes to `Finished` and a toast says `engineering "Stop" succeeded`.
   - If the dashboard misbehaves, run `aspire resource engineering stop` in the second terminal. It does the same thing.
4. Say what the audience is looking at: the app is gone, the workflow is not. Wait about 5 seconds. Stopping at 2 to 8 seconds after the POST lands inside the warp core step.
5. Click the same button again (it is now a play button), or run `aspire resource engineering start`. The state goes back to `Running`.
6. Poll the run:

   ```bash
   curl localhost:5301/jumps/<instanceId>
   ```

   It returns `"status":"RUNNING"` for a few seconds, then `"status":"COMPLETED"` with the output. In the runs below, completion came 10 to 15 seconds after the restart.

While the app is stopped, `curl` to port 5301 fails with a refused connection, because the HTTP API is the app. That is expected. Do not poll during the gap.

## What the audience should watch

- The `engineering` logs go quiet when you stop the app, then start again with a fresh startup banner.
- Right after the restart, the warp core line appears again. The activity that was running is run again.
- The three lines that follow (sensor array, jump, workflow completed) arrive as normal.
- The `Lieutenant Commander Okafor plots a course` line does **not** appear a second time. PlotCourse finished before the crash, so the workflow does not run it again.
- The final output still carries the course `Course Vesper Reach-4821.3 laid in`.

The output is built from a fixed string, so the output alone cannot show whether the course was replotted. The logs are the proof.

## Evidence from the verified run

Instance `c8da9354-d3d1-4648-b847-376dfcf0158f`. Timestamps are UTC from `aspire logs engineering -t -f -n 1`, captured across the whole stop and start:

```
2026-11-27T15:36:03.578Z [engineering]       Lieutenant Commander Okafor plots a course to Vesper Reach for stardate 4821.3. ...
2026-11-27T15:36:05.630Z [engineering]       Commander Lindqvist brings the warp core up to full charge for 'Course Vesper Reach-4821.3 laid in'. ...
2026-11-27T15:36:07.343Z [engineering] Executing command 'stop'.
2026-11-27T15:36:07.465Z [engineering]       Application is shutting down...
2026-11-27T15:36:13.175Z [engineering] Executing command 'start'.
2026-11-27T15:36:15.206Z [engineering]       Commander Lindqvist brings the warp core up to full charge for 'Course Vesper Reach-4821.3 laid in'. ...
2026-11-27T15:36:21.453Z [engineering]       Ensign Varga aligns the sensor array. ...
2026-11-27T15:36:24.519Z [engineering]       Captain Varn says the word. ...
2026-11-27T15:36:26.561Z [engineering]       Workflow execution completed: Name='JumpWorkflow', InstanceId='c8da9354-d3d1-4648-b847-376dfcf0158f'
```

Plot course appears once. Charge warp core appears twice.

## The at-least-once point

A workflow runs each activity at least once, not exactly once. Diagrid records an activity as done only when the app reports its result. Completed activities are never run again. The activity that was in progress when the app died has no recorded result, so it runs again from the start.

That is the second warp core line in the logs. Here it is a log message and nothing is lost. If the activity charged a card, sent an email or wrote a row, the crash would do that twice.

So an activity with a side effect has to be safe to run twice. Use an idempotency key, such as the workflow instance ID plus the activity name, and have the thing you call ignore a repeat of the same key.

## Timing: do not stop too early

In a second, deliberately early run (instance `8d422c67-2bdb-4ac5-ab40-5670b004b48e`), the app was stopped about 1 second after the POST, before ChargeWarpCore had started. The course line appeared twice:

```
2026-11-27T15:37:33.186Z [engineering]       Lieutenant Commander Okafor plots a course to Vesper Reach ...
2026-11-27T15:37:34.104Z [engineering] Executing command 'stop'.
2026-11-27T15:37:34.250Z [engineering]       Application is shutting down...
2026-11-27T15:37:44.573Z [engineering] Executing command 'start'.
2026-11-27T15:37:46.570Z [engineering]       Lieutenant Commander Okafor plots a course to Vesper Reach ...
```

The workflow still completed. But PlotCourse had started and the app died before its result was recorded, so it ran again. That is the at-least-once rule showing up one step earlier, and it undercuts the "completed work is not repeated" point. Wait for the warp core line before you click stop.

## Logs

`aspire logs engineering` after a restart shows only the new process, not the lines from before the stop. Reading the dashboard console logs after a restart was not checked in these runs. The follow command (`aspire logs engineering -t -f -n 1`) started before the jump kept the lines from both sides of the restart, so that is the safer way to show before and after. Start it before step 1.

## Restart with nothing running

Stopping and starting `engineering` with no workflow in flight leaves the app able to schedule. After a dashboard stop and start (app back at 16:37:00), a new jump (`378b8255-1402-4449-89f4-f3326d189ded`) was accepted with `202` and reached `COMPLETED` in about 15 seconds. If your timing slips and you restart too late, the demo still works.

## Known noise

After each start the log shows warnings such as `Workflow 'JumpWorkflow' is already registered`. They are harmless here. Ignore them if the audience asks.
