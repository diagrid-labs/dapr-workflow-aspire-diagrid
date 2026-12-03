# Demo 6: workflow access policies

Demo 5 shows one app scheduling an activity in another. This one shows somebody deciding whether
that is allowed. Same two apps, same cross-app call: one activity permitted, one refused, by policy
rather than by code.

Run by hand on Windows on 3 December 2026, with Aspire 17, Diagrid CLI 1.149.0 and the
`meridian-jump` Diagrid project.

**This demo needs Diagrid.** `WorkflowAccessPolicy` is a Diagrid resource with no open source Dapr
equivalent, so it is the one demo that does not work with `USE_DIAGRID=false`. Dapr's nearest
upstream feature is `Configuration.accessControl`, which governs service invocation between apps,
not who may schedule a workflow or an activity.

Running it with `USE_DIAGRID=false` does not fail in a way you would notice: there is no policy on
the open source side, so `POST /jumps/restricted-scan` **completes** and returns Lieutenant Kane's
sector sweep. The demo silently succeeds instead of visibly failing, which is the worse outcome on
stage. Check the switch before you run it.

## How it works

[`policies/navigation-activities.yaml`](../policies/navigation-activities.yaml) says that
`engineering` may schedule `PlotCourseActivity` inside `navigation`. It says nothing else, and a
workflow access policy is an allow-list: a call with no matching rule is refused.

So `MultiAppJumpWorkflow` from demo 5 still runs, and `RestrictedScanWorkflow` does not. Both live
in `engineering`, both target `navigation`, and both use the same `TargetAppId` option. The only
difference is which activity they ask for.

That is the lesson worth saying out loud: the policy's caller is an **app**, not a workflow. Two
workflows side by side in `engineering` share one identity, so nothing can tell them apart by which
one is calling. What the policy can tell apart is the activity they target.

The `scopes` field is the other thing to point at. It names `navigation` alone. Left empty, the
policy would apply to every app in the project, and since it is default-deny it would refuse every
activity call this one rule does not permit, across every demo.

## Before you start

1. Apply the policy:

   ```bash
   diagrid apply -f policies/navigation-activities.yaml --project meridian-jump
   ```

   `apply` is an upsert, so it works whether or not the policy is already there.
   `diagrid workflow access-policy create` is the alternative, but it errors on a policy that
   exists.

2. Wait until it is ready:

   ```bash
   diagrid workflow access-policy list --project meridian-jump
   ```

   It shows `processing` first and then `ready`. Sending the requests while it is still processing
   proves nothing either way.

3. Start the apps the way the [README](../README.md#run-the-apps) describes, with `USE_DIAGRID`
   unset.

## The procedure

Send the requests from [`../http/demo6-access-policies.http`](../http/demo6-access-policies.http),
or with `curl`. These are written for bash; in Windows PowerShell use `curl.exe`.

1. The allowed call:

   ```bash
   curl -X POST localhost:5301/jumps/multi-app -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Poll it with `curl localhost:5301/jumps/<instanceId>`. It completes, and the `course` field
   names Ensign Varga, so the activity ran in `navigation`.

2. The refused call:

   ```bash
   curl -X POST localhost:5301/jumps/restricted-scan -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Poll it the same way.

## What to look for

The refused run fails, quickly, and says why:

```json
{
    "instanceId": "6b88dce9-90b0-42a1-82b2-c43e8b156057",
    "status": "FAILED",
    "output": null,
    "error": "Task failed: access denied by workflow access policy"
}
```

It reached `FAILED` within three seconds of the POST. That speed matters on stage: demo 5 has a
failure mode that looks similar and is not. With `navigation` stopped, demo 5 sits at `RUNNING`
with `error: null` and nothing saying why, as [demo 5's notes](demo-5-multi-app.md) record. A policy
refusal is the opposite: fast, `FAILED`, and named.

So if you see `RUNNING` and no error here, that is not the policy working. Check that `navigation`
is up.

## In the Diagrid console

The refused run is at
`/workflows/names/engineering/RestrictedScanWorkflow`, which is where the act's last scene lands.
It is the one place the failure is visible without polling: the run and its error, next to the
`MultiAppJumpWorkflow` runs that were allowed.

## Afterwards

The policy stays in the project until it is removed:

```bash
diagrid workflow access-policy delete navigation-activities --project meridian-jump
```

Leaving it applied costs nothing at run time, but demo 5 then depends on a policy that is in no
AppHost and in no CI. If you leave it, say so to whoever runs the demos next.
