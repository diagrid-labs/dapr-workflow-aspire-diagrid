# Demo 4: crash and recover

You start a jump, stop the app while the warp core is charging, start it again, and the jump finishes. The workflow state lives in Diagrid, not in the app, so a dead app does not lose the run.

This was run by hand on Windows with Aspire 17 and the `meridian-jump` Diagrid project. Five interrupted runs were made. Which control stopped the app in each:

| Instance | Stop | Control |
|---|---|---|
| `c8da9354-d3d1-4648-b847-376dfcf0158f` | late, during warp core | `aspire resource engineering stop` |
| `4069a39d-9821-4c4d-b21f-8ca8a1ebe1a6` | late, during warp core | dashboard stop button, start from the dashboard console page |
| `8d422c67-2bdb-4ac5-ab40-5670b004b48e` | early, about 1s after the POST | dashboard stop button |
| `e3d56673-29fe-4f6d-b8fe-dd483e7bb569`, `5f835bfd-b504-4b83-b038-be05f3126e3b` | late | `aspire resource engineering stop` |

All five completed. Times in this document are UTC, as the logs print them. Local time on the test machine was one hour ahead.

## Before you go on stage

1. `cd MeridianJump/AppHost` and run `aspire run`.
2. Open the dashboard URL it prints. Find the `engineering` row on the Resources page. Leave `engineering-diagrid-proxy` alone.
3. Check the `engineering` row shows `Running` and has the `http://localhost:5301` link.
4. Open the **Console logs** page for `engineering` in the dashboard (`/consolelogs/resource/engineering`). Keep it open the whole time. It has its own stop/start button next to "Resource actions", so you can stop and start from this page and the logs stay on screen. Do not click the trash icon, which clears the view.
5. In a second terminal, have the jump command ready (step 1). Optionally also run `aspire logs engineering -t -f -n 1` there as a backup record.

## The procedure

1. Start a jump:

   ```bash
   curl -X POST localhost:5301/jumps -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Copy the `instanceId` from the response.

2. Watch the console logs. **Do not click stop until you see the line starting `Commander Lindqvist brings the warp core up`.** If you stop before it appears, PlotCourse runs a second time and the proof is gone (see "Do not stop too early" below). That line appears about 2 seconds after the POST, and the warp core step then runs for 6 seconds, so you have a few seconds to act.
3. Click the stop button (the filled square) next to "Resource actions", or on the `engineering` row on the Resources page. The state changes to `Finished`, and the console shows `Executing command 'stop'.` and `Application is shutting down...`.
   - If the button misbehaves, run `aspire resource engineering stop` in the second terminal. It does the same thing.
4. Say what the audience is looking at: the app is gone, the workflow is not. Wait about 5 seconds.
5. Click the same button again (it is now a play button), or run `aspire resource engineering start`. The state goes back to `Running`.
6. Poll the run:

   ```bash
   curl localhost:5301/jumps/<instanceId>
   ```

   The first poll or two can fail with a refused connection while the app comes up. Try again. It then returns `"status":"RUNNING"` for a few seconds, and `"status":"COMPLETED"` with the output. Completion came 10 to 15 seconds after the restart in the runs above.

While the app is stopped, `curl` to port 5301 fails with a refused connection, because the HTTP API is the app. That is expected. Do not poll during the gap.

### If the run does not complete

- Look at the `engineering` state. If it is not `Running`, click start again. If it does not come back, read the last lines of the console for the error.
- If the state is `Running` but the status is still `RUNNING` after about 20 seconds, stop and start `engineering` once more, and keep polling.
- If it still does not move, start a fresh jump (step 1). A restart with nothing in flight leaves the app able to schedule, so a new jump will run to completion. You lose the "same run survived" moment but still show the app coming back.

## What the audience should watch

- The `engineering` console goes quiet when you stop the app, then prints a fresh startup banner. The lines from before the stop stay above it.
- Right after the restart, the warp core line appears again. The activity that was running is run again.
- The lines that follow (sensor array, jump, workflow completed) arrive as normal.
- The `Lieutenant Commander Okafor plots a course` line does **not** appear a second time. PlotCourse finished before the crash, so the workflow does not run it again. This is the proof.
- The final output carries the course `Course Vesper Reach-4821.3 laid in`. That is a sanity check only. The string is fixed, so it would read the same if the course had been replotted. The logs are the proof.

## Evidence

The dashboard console keeps the lines from before the stop. In the dashboard run (instance `4069a39d-9821-4c4d-b21f-8ca8a1ebe1a6`), the console page showed this after the stop, before the restart (line numbers are the dashboard's):

```
35  Jump to Vesper Reach ordered for stardate 4821.3.
37  Lieutenant Commander Okafor plots a course to Vesper Reach for stardate 4821.3. The stars are cooperating, for once.
39  Scheduled workflow 'JumpWorkflow' with instance ID '4069a39d-9821-4c4d-b21f-8ca8a1ebe1a6'
41  Commander Lindqvist brings the warp core up to full charge for 'Course Vesper Reach-4821.3 laid in'. ...
42  Executing command 'stop'.
44  Application is shutting down...
56  Successfully executed command 'stop'.
```

After the restart, the same page continued the numbering (lines 68 to 99) and ended with:

```
92  Commander Lindqvist brings the warp core up to full charge for 'Course Vesper Reach-4821.3 laid in'. ...
94  Ensign Varga aligns the sensor array. Warp core charged to 100%, ...
96  Captain Varn says the word. Sensor array aligned. ...
98  Workflow execution completed: Name='JumpWorkflow', InstanceId='4069a39d-9821-4c4d-b21f-8ca8a1ebe1a6'
```

The same run from `aspire logs engineering -t -f -n 1`, with timestamps:

```
2026-11-27T15:45:46.132Z  Lieutenant Commander Okafor plots a course to Vesper Reach ...
2026-11-27T15:45:48.194Z  Commander Lindqvist brings the warp core up to full charge ...
2026-11-27T15:45:51.743Z  Executing command 'stop'.
2026-11-27T15:45:51.906Z  Application is shutting down...
2026-11-27T15:46:00.629Z  Executing command 'start'.
2026-11-27T15:46:02.442Z  Commander Lindqvist brings the warp core up to full charge ...
2026-11-27T15:46:08.561Z  Ensign Varga aligns the sensor array. ...
2026-11-27T15:46:11.605Z  Captain Varn says the word. ...
2026-11-27T15:46:13.650Z  Workflow execution completed: Name='JumpWorkflow', InstanceId='4069a39d-9821-4c4d-b21f-8ca8a1ebe1a6'
```

Plot course appears once. Charge warp core appears twice. Instance `c8da9354-d3d1-4648-b847-376dfcf0158f` gave the same pattern.

## The at-least-once point

A workflow runs each activity at least once, not exactly once. Diagrid records an activity as done only when the app reports its result. Completed activities are never run again. The activity that was in progress when the app died has no recorded result, so it runs again from the start.

That is the second warp core line in the logs. Here it is a log message and nothing is lost. If the activity charged a card, sent an email or wrote a row, the crash would do that twice.

So an activity with a side effect has to be safe to run twice. Use an idempotency key, such as the workflow instance ID plus the activity name, and have the thing you call ignore a repeat of the same key.

## Do not stop too early

In the early run (instance `8d422c67-2bdb-4ac5-ab40-5670b004b48e`), the app was stopped about 1 second after the POST, before ChargeWarpCore had started. The course line appeared twice:

```
2026-11-27T15:37:33.186Z  Lieutenant Commander Okafor plots a course to Vesper Reach ...
2026-11-27T15:37:34.104Z  Executing command 'stop'.
2026-11-27T15:37:34.250Z  Application is shutting down...
2026-11-27T15:37:44.573Z  Executing command 'start'.
2026-11-27T15:37:46.570Z  Lieutenant Commander Okafor plots a course to Vesper Reach ...
```

The workflow still completed. But PlotCourse had started and the app died before its result was recorded, so it ran again. That is the at-least-once rule showing up one step earlier, and it removes your "completed work is not repeated" proof. The warp core line is the cue, not a stopwatch.

## Logs from the terminal

`aspire logs engineering` run after a restart shows only the new process, not the lines from before the stop. The dashboard console page and the follow command (`aspire logs engineering -t -f -n 1`, started before the jump) both keep the lines across the restart. Use one of those, not a fresh `aspire logs`.

## Restart with nothing running

Stopping and starting `engineering` with no workflow in flight leaves the app able to schedule. After a dashboard stop and start (app back at 15:37:00), a new jump (`378b8255-1402-4449-89f4-f3326d189ded`) was accepted with `202` and reached `COMPLETED` in about 15 seconds. If your timing slips and you restart with nothing running, the demo still works.

## Known noise

After each start the log shows warnings such as `Workflow 'JumpWorkflow' is already registered`. They are harmless here. Ignore them if the audience asks.
