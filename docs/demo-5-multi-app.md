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

## If the demo looks hung: `navigation` is not running

If `navigation` is down when the workflow schedules its activity, nothing fails. Dapr keeps retrying, the workflow stays in `RUNNING`, and no error appears anywhere. From the audience's seat this looks identical to a bug.

What it looked like (run `625bce1c-315d-4d57-80f5-b6e51a14c4c1`, `navigation` stopped with `aspire resource navigation stop`):

- `POST /jumps/multi-app` returned an `instanceId` as normal.
- `engineering` logged `Multi-app jump to Vesper Reach ordered for stardate 4821.4.` and then nothing more.
- Polling `GET /jumps/<instanceId>` returned `"status":"RUNNING","output":null,"error":null` at 16:29:51, 16:30:11, 16:30:31 and 16:31:06, more than 100 seconds after the start. It never moved to `FAILED`.
- No `navigation` log line, no `Commander Lindqvist` line, no error in the `engineering` console.

Recovery: start `navigation` (`aspire resource navigation start`, or the play button on its row in the Resources page). At 16:31:08 it was started; the same run completed by 16:31:28 with Ensign Varga's course, without a new POST. The run continues, it does not need restarting.

So if the jump sits in `RUNNING` with the `engineering` console silent right after the "ordered" line, look at the `navigation` row first.
