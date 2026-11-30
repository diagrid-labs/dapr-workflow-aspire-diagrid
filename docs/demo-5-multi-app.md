# Demo 5: multi-app workflows

A workflow running in `engineering` schedules its first activity inside a different app, `navigation`, and then carries on with `engineering`'s own activities. Two apps, two Diagrid identities, one run.

Run by hand on Windows with Aspire 17 and the `meridian-jump` Diagrid project. Times below are UTC, as the logs print them.

## How it works

`MultiAppJumpWorkflow` calls `PlotCourseActivity` with `new WorkflowTaskOptions(TargetAppId: "navigation")`. `TargetAppId` is a member of `Dapr.Workflow.WorkflowTaskOptions` in Dapr.Workflow 1.19.1.

Both apps define a type called `PlotCourseActivity`. Dapr routes activities by name, so the target app decides which one runs. That also means a completed run on its own proves nothing: if the target were ignored, `engineering` would run its own version and the workflow would still finish.

## Before you go on stage

1. `cd MeridianJump/AppHost` and run `aspire run`.
2. On the Resources page check that both `engineering` (port 5301) and `navigation` (port 5302) show `Running`. Check `navigation` in particular, see "If the demo looks hung" below.
3. Open the Console logs page for both apps in their own tabs.

## The procedure

1. Start a multi-app jump:

   ```bash
   curl -X POST localhost:5301/jumps/multi-app -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

2. Poll it with `curl localhost:5301/jumps/<instanceId>`. It completes after roughly 15 seconds.

## What to look for

The proof is the officer's name. In the `navigation` console:

```
Navigation: Ensign Mira Varga plots a course to Vesper Reach for stardate 4821.3. ...
```

In the output, the `course` field starts with `Ensign Varga's course ... laid in from Navigation`. The `engineering` console has no Lieutenant Commander Okafor line, because `engineering`'s own `PlotCourseActivity` never ran. If you see Okafor's line in `engineering`, the activity ran in the wrong app.

Run `a1cf709f-dc49-4651-a28b-98de7f942dc0` completed this way.

## In the Diagrid console

Open the `meridian-jump` project and the run of `MultiAppJumpWorkflow` under the `engineering` app. Checked through the Diagrid tools, which return the run record; I assumed this matches what the console shows but did not verify that (run `a7f3cd2d-e56d-4b66-91af-12f4b219c7cc`). The web page itself was not looked at by eye, so treat the layout as unchecked.

- The project lists two apps, `engineering` and `navigation`, both `ready`. These are the two identities.
- The run belongs to `engineering` only. There is no separate run under `navigation`, and no child-workflow link, because the activity is one step of the same run.
- The run's history and graph show one node per activity. `PlotCourseActivity` carries the metadata `app_id: navigation`, on both its scheduled and completed events. The other three activities (`ChargeWarpCoreActivity`, `AlignSensorArrayActivity`, `EngageJumpActivity`) carry no `app_id`, meaning they ran in the app that owns the run. That `app_id: navigation` field was found through the Diagrid tools, not seen in the web UI, and it is a weak signal. **The proof is the officer's name**, in the `navigation` console and in the `course` field of the API output. Treat the Diagrid console as supporting colour at best.
- The graph is a plain straight line of four nodes with nothing drawn per app. The activity inputs and outputs showed as withheld (the organisation's data-sharing level is metadata), so the officer's name is not visible there. Use the `navigation` console for the name.

## Telling a hang from a failure

If the jump has not finished after a normal run's 15 seconds or so, check two things together:

1. The `navigation` row on the Resources page shows anything other than `Running` (it shows `Finished` after a stop).
2. The `engineering` console is silent right after the "Multi-app jump ... ordered" line.

Both together means navigation is down and the run is waiting, not broken. A real failure is expected to show `FAILED` and an error in the poll; that half was not observed in this task.

## If the demo looks hung: `navigation` is not running

If `navigation` is down when the workflow schedules its activity, nothing fails and the workflow stays in `RUNNING`. Dapr is expected to be retrying the activity; I only observed the `RUNNING` status, not the retries. No error appeared in the `engineering` console, in the poll output or in the Diagrid run view (see below). From the audience's seat this looks identical to a bug.

What it looked like (run `625bce1c-315d-4d57-80f5-b6e51a14c4c1`, `navigation` stopped with `aspire resource navigation stop`):

- `POST /jumps/multi-app` returned an `instanceId` as normal.
- `engineering` logged `Multi-app jump to Vesper Reach ordered for stardate 4821.4.` and then nothing more.
- Polling `GET /jumps/<instanceId>` returned `"status":"RUNNING","output":null,"error":null` at 16:29:51, 16:30:11, 16:30:31 and 16:31:06, more than a minute after the POST (`navigation` was stopped at about 16:29:25 and the POST followed a few seconds later; the last poll was at 16:31:06). It never moved to `FAILED`.
- No `navigation` log line, no `Commander Lindqvist` line, no error in the `engineering` console.
- In the Diagrid run view (second hung run `aaa172c8-8c4f-43eb-8230-e515d1b46950`, looked at 60 seconds after the POST) the status was `running` and the history held only the `ExecutionStarted` event. There was **no pending `PlotCourseActivity` entry**: the graph showed only the start node. So the console does not show a waiting activity. It looks like a run that has not got to its first step.
- The `navigation` app in the Diagrid project still showed `ready` while its process was stopped. Do not rely on that.
- The only signal that points at the cause is the `navigation` row in the Aspire Resources page, showing `Finished`.

Recovery: start `navigation` (`aspire resource navigation start`, or the play button on its row in the Resources page). At 16:31:08 it was started; the same run completed by 16:31:28 (the second hung run, `aaa172c8-8c4f-43eb-8230-e515d1b46950`, was also `COMPLETED` within 30 seconds of starting navigation at 16:45:43) with Ensign Varga's course, without a new POST. The run continues, it does not need restarting.

So if the jump sits in `RUNNING` with the `engineering` console silent right after the "ordered" line, look at the `navigation` row first.

## Yellow text on startup

Both apps print `warn: Dapr.Workflow.Worker.WorkflowsFactory ... '<name>' is already registered` for every workflow and activity they register. Pre-existing: it was reproduced on `engineering` at the commit before demo 5. The cause was not found and was not investigated further, and nothing was changed. Do not scroll the startup logs on screen.
