# dapr-workflow-aspire-diagrid

Five short demos of durable execution with Dapr Workflow, .NET Aspire and Diagrid. They were built for a Microsoft Reactor livestream on 9 December 2026, and you can run them yourself.

The story is a starship called Meridian. A jump to a new destination is a workflow: plot a course, charge the warp core, align the sensors, engage. Each demo shows one thing a workflow does for you.

| Demo | Name | Workflow | What it shows |
|---|---|---|---|
| 1 | Chaining | `JumpWorkflow` | Four activities, one after the other |
| 2 | Fan-out | `PreJumpChecksWorkflow` | Four checks at once, then one summary |
| 3 | Human in the loop | `AuthorizedJumpWorkflow` | The workflow waits for an approval |
| 4 | Crash and recover | `JumpWorkflow` | Stop the app mid-run, start it, the run finishes |
| 5 | Multi-app | `MultiAppJumpWorkflow` | One activity runs in a different app |

Five demos, four workflows: demo 4 reuses demo 1's workflow. On stage the order is 1, 4, 3, 2, 5 (see [Run of show](#run-of-show)).

## How it fits together

```mermaid
flowchart LR
    You[curl or demos.http] -->|HTTP| Eng[engineering :5301]
    AppHost[Aspire AppHost] -. starts .-> Eng
    AppHost -. starts .-> Nav[navigation :5302]
    Eng <-->|workflow state| Diagrid[(Diagrid project meridian-jump)]
    Nav <-->|activity work| Diagrid
```

- `engineering` hosts all four workflows and an HTTP API on port 5301.
- `navigation` is a second app on port 5302. Only demo 5 uses it.
- The Aspire AppHost starts both apps and connects each one to a Diagrid project called `meridian-jump`. The workflow state lives in Diagrid, not in the apps.

## Prerequisites

- A Diagrid account, and an organization you can create projects in.
- [.NET SDK 10](https://dotnet.microsoft.com/download). Built with `10.0.402`.
- The [Aspire CLI](https://aspire.dev). The `Aspire.Hosting.*` packages in this repo are 17.0.0. The Aspire CLI I used was 13.6.0, and it ran them fine. I did not try other CLI versions.
- The [Diagrid CLI](https://docs.diagrid.io). The integration documents 1.85.0 or newer as its floor. I used 1.141.0.
- A local clone of [`diagridio/diagrid-aspire`](https://github.com/diagridio/diagrid-aspire), explained in the next section.

Log in once:

```bash
diagrid login
```

## Set up

### 1. Pack the Diagrid integration

The AppHost uses the `Diagrid.Aspire.Hosting` package, which is not published to NuGet yet. This repo packs it from a clone into `local-packages/`, and `nuget.config` already lists that folder as a package source.

```bash
git clone https://github.com/diagridio/diagrid-aspire ../diagrid-aspire
scripts/pack-integration.sh ../diagrid-aspire          # macOS or Linux
scripts/pack-integration.ps1 -Path ../diagrid-aspire   # Windows PowerShell
```

The script prints the commit it packed and a `Version:` line such as `1.0.0-local.202611271559`.

I verified the demos against that exact build, `1.0.0-local.202611271559`, packed from `diagrid-aspire` commit `7eca462`. That commit is now merged upstream as `17bbd52`. It fixes a bug where the second `aspire run` hung forever. A pack from `main` contains the fix, but it is a newer build. I ran the steps in this README once more from a clean copy with a `main` pack, `1.0.0-local.202611271755` from `diagrid-aspire` commit `9504a6f`, and every request in `demos.http` behaved as described below. That was one pass. The full verification of all five demos, including the Diagrid console checks, was on `...1559`.

Every pack gets a new timestamp in its version, so yours will not match the version pinned in `MeridianJump/AppHost/AppHost.csproj`. Point the project at yours:

```bash
dotnet add MeridianJump/AppHost/AppHost.csproj package Diagrid.Aspire.Hosting --version <the Version line>
```

If you skip that step after packing, the build still succeeds, but with a different integration build than the one I verified (see above). The only sign is warning `NU1603`: pinned version not found, a newer one resolved. It is easy to miss in the build output. Treat the demos as unverified on that build. If you never packed, restore fails with `error NU1101: Unable to find package Diagrid.Aspire.Hosting`.

### 2. Build

```bash
dotnet build MeridianJump/MeridianJump.sln
```

### 3. Run

```bash
cd MeridianJump/AppHost
aspire run
```

`aspire run` prints a dashboard URL. Open it and wait until `engineering` and `navigation` both show `Running` on the Resources page.

At startup the integration uses the Diagrid CLI to create the Diagrid project `meridian-jump` if your organization does not have one, or to connect to it if it does. It registers `engineering` and `navigation` as apps in that project and starts a proxy resource next to each (`engineering-diagrid-proxy`, `navigation-diagrid-proxy`). The project is created with managed workflow enabled. The AppHost sets no region, so a new project gets the CLI's default for your organization. Mine is in `diagrid-aws-eu-west`. I did not watch a first run in an organization with no `meridian-jump`, so expect that start to be slower and less predictable than later ones.

I verified the demos on the organization `Marc-prod`.

### Before you screen-share

- Do not run `aspire describe` on screen. It prints `DAPR_API_TOKEN` and an OTLP key in plain text. To look at a resource, use the Resources page in the dashboard, or `aspire resource <name> <command>`.
- Both apps print `warn: Dapr.Workflow.Worker.WorkflowsFactory ... '<name>' is already registered` at startup, for every workflow and activity. This was already there before demo 5 was added. I did not find the cause and changed nothing. Do not scroll up through the startup logs on screen.
- The Diagrid console may not show the proof for demo 5. As far as I could check through the Diagrid MCP tools, which return the record of a workflow run, activity inputs and outputs are withheld at the organization's data-sharing level, so the officer's name is not visible. I did not look at the web console by eye. See [`docs/demo-5-multi-app.md`](docs/demo-5-multi-app.md).

## The demos

Every request is in [`demos.http`](demos.http), in stage order. It works with the VS Code REST Client extension. The sections below show the `curl` equivalent. They are written for bash. On Windows PowerShell, use `curl.exe` instead of `curl`.

All demos take the same body:

```json
{ "destination": "Vesper Reach", "stardate": "4821.3" }
```

Every start call returns `202` with an `instanceId`. Poll the run with `GET /jumps/{instanceId}`, which returns a `status` (`RUNNING` or `COMPLETED`, or `FAILED` on an error) and, once completed, an `output`.

### Demo 1: chaining

```bash
curl -X POST localhost:5301/jumps -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
curl localhost:5301/jumps/<instanceId>
```

Watch the `engineering` console. Four officers each do one step in order: plot the course, charge the warp core, align the sensor array, engage the jump. The run took about 13.6 seconds when I measured it.

A workflow is ordinary code calling activities in sequence, and each step's result is recorded.

### Demo 2: fan-out

```bash
curl -X POST localhost:5301/prejump-checks -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
curl localhost:5301/jumps/<instanceId>
```

The workflow starts four subsystem checks at once, waits for all of them, then hands the reports to one summary activity. It took 7.1 seconds, against 16 seconds when the same checks run one after the other.

Starting every activity before awaiting any of them runs them in parallel, so the run takes as long as the slowest check.

### Demo 3: human in the loop

```bash
curl -X POST localhost:5301/jumps/authorized -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
curl localhost:5301/jumps/<instanceId>
curl -X POST localhost:5301/jumps/<instanceId>/authorize
```

The workflow plots a course, then parks until the captain authorizes. Polling shows `RUNNING`. After the authorize call it completes with the outcome `Approved`. Add `?approved=false` to the authorize call to see a refusal. The workflow is set to time out after 2 minutes without an authorization and abort the jump. I did not wait out the timeout.

A workflow can wait for an outside event, with a durable timer guarding the wait.

### Demo 4: crash and recover

Start the same jump as demo 1. While the warp core is charging, stop `engineering`, wait a few seconds and start it again. The same run finishes without a new request. In the console you should see the course plotted once and the warp core charge twice.

The charge runs twice because an activity runs at least once, not exactly once. The activity in progress when the app died had no recorded result, so it ran again. An activity with a side effect has to be safe to run twice.

The full procedure, including when it is too early to stop, is in [`docs/demo-4-crash-and-recover.md`](docs/demo-4-crash-and-recover.md). That document says which parts were rehearsed and which are only expected. Read it before you do this live.

### Demo 5: multi-app

```bash
curl -X POST localhost:5301/jumps/multi-app -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
curl localhost:5301/jumps/<instanceId>
```

The workflow runs in `engineering`, but its first activity runs in `navigation`. The proof is the officer's name. The `navigation` console prints `Navigation: Ensign Mira Varga plots a course`, the `course` field in the output starts with `Ensign Varga's course`, and the `engineering` console has no Lieutenant Commander Okafor line.

If `navigation` is not running, no failure showed up. Dapr is expected to be retrying the activity, but I only observed the `RUNNING` status, not the retries. The run stayed `RUNNING` and no error appeared in the `engineering` console, the poll output or the Diagrid run view. If a demo 5 run looks hung, check the `navigation` row on the Resources page first. Starting `navigation` lets the same run finish. The evidence is in [`docs/demo-5-multi-app.md`](docs/demo-5-multi-app.md).

## Run of show

This section is for the presenter. The order is chaining, crash and recover, human in the loop, fan-out, multi-app, which is demos 1, 4, 3, 2, 5. Start `aspire run` before the stream. Keep one browser tab on the dashboard Resources page and a terminal for `curl` or `demos.http`. For demo 4, the plan is the sequence that was verified: stop `engineering` from the Resources page, then open its Console logs page, where the lines from before the stop are still present. To catch the cue line before you stop, run `aspire logs engineering -t -f -n 1` in a second terminal before the POST. Keeping the Console logs page open in its own tab while stopping from the Resources tab was not tried, so try it at rehearsal before relying on it (see [`docs/demo-4-crash-and-recover.md`](docs/demo-4-crash-and-recover.md)). On Windows PowerShell, use `curl.exe` instead of `curl`, or send the requests from `demos.http`. In PowerShell 5.1 `curl` is an alias that does not take these arguments. Check that `navigation` shows `Running`, because a stopped `navigation` makes demo 5 look broken.

| Demo | Do | Say | Point at |
|---|---|---|---|
| 1 | `POST /jumps`, then poll | "A jump is four steps in a row. Each step is an activity, and the workflow is the code that calls them." | The four officer lines in the `engineering` console |
| 4 | `POST /jumps`. Wait for the warp core line, stop `engineering`, wait about 5 seconds, start it, poll | "The app is gone. The workflow is not. Its state is in Diagrid." | The course plotted once, the warp core charged twice. Explain why: at least once. The restart prints the "already registered" warnings (see above and the Known noise note in the demo 4 doc). Keep the console scrolled to the bottom and carry on |
| 3 | `POST /jumps/authorized`, poll, then `POST .../authorize` | "The workflow is waiting for the captain. It is not holding a thread or a connection." | `RUNNING` while parked, `Approved` after the call. Send the authorize call within 2 minutes of the start |
| 2 | `POST /prejump-checks`, poll | "Four checks at once. Sixteen seconds one after the other, about seven this way." | The checks starting together in the console |
| 5 | `POST /jumps/multi-app`, poll | "The workflow lives in engineering. Its first step runs in a different app." | The officer's name in the `navigation` console and the `course` field. Not the Diagrid console |

Demo 4 step by step. After step 4 the restart prints the startup warnings in the console. Stay at the bottom of the console and carry on, since the warnings are the known noise from the startup note above. Do not click stop until the console shows the line starting `Commander Lindqvist brings the warp core up`. That line appears about 2 seconds after the POST, and the warp core step then runs for 6 seconds.

1. Send `POST /jumps` and copy the `instanceId`.
2. When the warp core line appears, click stop on the `engineering` row of the Resources page. Or run `aspire resource engineering stop`.
3. Wait about 5 seconds. Do not poll while the app is stopped, because the connection is refused.
4. Click start on the same row, or run `aspire resource engineering start`.
5. Poll `GET /jumps/<instanceId>`. In the runs I did it showed `COMPLETED` 10 to 15 seconds after the restart.

If it does not complete, the recovery steps in [`docs/demo-4-crash-and-recover.md`](docs/demo-4-crash-and-recover.md) apply. They were not rehearsed.

## Links

- [Dapr Workflow documentation](https://docs.dapr.io/developing-applications/building-blocks/workflow/)
- [Diagrid free tier](https://www.diagrid.io/pricing)
- [Dapr University](https://www.diagrid.io/dapr-university)
