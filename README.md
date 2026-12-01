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
    You[REST Client or curl] -->|HTTP| Eng[engineering :5301]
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

Log in once:

```bash
diagrid login
```

## Set up

### 1. Build

```bash
dotnet build MeridianJump/MeridianJump.sln
```

### 2. Run

```bash
cd MeridianJump/AppHost
aspire run
```

`aspire run` prints a dashboard URL. Open it and wait until `engineering` and `navigation` both show `Running` on the Resources page.

At startup the integration uses the Diagrid CLI to create the Diagrid project `meridian-jump` if your organization does not have one, or to connect to it if it does. It registers `engineering` and `navigation` as apps in that project and starts a proxy resource next to each (`engineering-diagrid-proxy`, `navigation-diagrid-proxy`). The AppHost sets no region, so a new project gets the CLI's default for your organization. Mine is in `diagrid-aws-eu-west`. I did not watch a first run in an organization with no `meridian-jump`, so expect that start to be slower and less predictable than later ones.

The project is created with managed workflow enabled, because the AppHost passes `EnableManagedWorkflow = true` and the workflows have no other state store to use. From Diagrid CLI 1.119.0 a new project gets a managed workflow store by default, so on a recent CLI the flag changes nothing. It is there for anyone nearer the 1.85.0 floor, where the old default was to leave the project without one.

I verified the demos on the organization `Marc-prod`, against `Diagrid.Aspire.Hosting` 2.0.0 from NuGet.

All five ran and finished. Demo 1 took about 14 seconds and demo 2 about 7. Demo 3 went down both the approval and the refusal path. Demo 5's output carried Ensign Varga's name in the course field, which is the proof the activity ran in the other app. Demo 4 I stopped mid-run and restarted, and the same instance id completed afterwards. After the restart `PlotCourseActivity` did not run again, because its result was already durable, while the activity that was in flight when I stopped did run again.

Two consecutive `aspire run` invocations both reached a listening 5301, the second in about 9 seconds, with the first confirmed stopped in between.

What I did not re-check on 2.0.0: the Diagrid console, a first run in an organization that has no `meridian-jump`, and the full two-minute authorisation timeout. The abort branch was checked once with the timer shortened to 20 seconds, on an earlier build, and I did not repeat it here. I also drove demo 4 with `aspire resource engineering stop` rather than the dashboard Resources page, and caught the warp core cue by polling `aspire logs` rather than watching a live tail, so the stage procedure in [`docs/demo-4-crash-and-recover.md`](docs/demo-4-crash-and-recover.md) is the one from the earlier verified run, not from this pass.

### Before you screen-share

- Do not run `aspire describe` on screen. It prints `DAPR_API_TOKEN` and an OTLP key in plain text. To look at a resource, use the Resources page in the dashboard, or `aspire resource <name> <command>`.
- Both apps print `warn: Dapr.Workflow.Worker.WorkflowsFactory ... '<name>' is already registered` at startup, for every workflow and activity. This was already there before demo 5 was added. I did not find the cause and changed nothing. Do not scroll up through the startup logs on screen.
- The Diagrid console may not show the proof for demo 5. As far as I could check through the Diagrid MCP tools, which return the record of a workflow run, activity inputs and outputs are withheld at the organization's data-sharing level, so the officer's name is not visible. I did not look at the web console by eye. See [`docs/demo-5-multi-app.md`](docs/demo-5-multi-app.md).

## The demos

Every request is in [`http/`](http), one file per demo, plus [`http/demo3-refusal.http`](http/demo3-refusal.http) for demo 3's refusal path. They work with the VS Code REST Client extension, which [`.vscode/extensions.json`](.vscode/extensions.json) recommends on a fresh clone. The sections below show the `curl` equivalent. They are written for bash. On Windows PowerShell, use `curl.exe` instead of `curl`.

All demos take the same body:

```json
{ "destination": "Vesper Reach", "stardate": "4821.3" }
```

REST Client resolves `{{jump.response.body.instanceId}}` from the named request above it, and only once that request has been sent in the same file. Send a `GET` before its `POST` and the placeholder goes out as text: the reply is `404` with `{"error":"No jump with instance id '{{jump.response.body.instanceId}}'."}`, which names its own cause. Send the `POST` and try again.

Every start call returns `202` with an `instanceId`. Poll the run with `GET /jumps/{instanceId}`, which returns a `status` and, once completed, an `output`. The status is `RUNNING` or `COMPLETED`, or `FAILED` on an error. `PENDING` means a run is scheduled and the worker has not picked it up yet. The authorize endpoint accepts that state, but I never managed to observe it: five starts, polled hard straight after the `202`, showed `RUNNING` every time.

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

The workflow plots a course, then parks until the captain authorizes. Polling shows `RUNNING`. After the authorize call it completes with the outcome `Approved`. Add `?approved=false` to the authorize call to see a refusal. The workflow is set to time out after 2 minutes without an authorization and abort the jump. I checked that branch once with the timer temporarily shortened to 20 seconds: the run reached `COMPLETED` with the outcome `TimedOut` and the detail `Jump aborted: no authorisation arrived in time`. I have never sat out the full 2 minutes, so the wall clock itself is untested.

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

## Driving the demos with DemoTime

The demos are scripted as [DemoTime](https://demotime.show) acts in [`.demo/`](.demo), one per demo, so the live run is a list of steps rather than a set of things to remember. Open the repo in VS Code, accept the two recommended extensions, then run `00-setup` first and the demo acts in stage order.

| Act | Demo |
| --- | --- |
| [`00-setup.yaml`](.demo/00-setup.yaml) | Starts the app and opens the dashboard. Run it before the stream. |
| [`01-demo1-chaining.yaml`](.demo/01-demo1-chaining.yaml) | Demo 1, chaining |
| [`02-demo4-crash.yaml`](.demo/02-demo4-crash.yaml) | Demo 4, crash and recover |
| [`03-demo3-human.yaml`](.demo/03-demo3-human.yaml) | Demo 3, human in the loop |
| [`04-demo2-fanout.yaml`](.demo/04-demo2-fanout.yaml) | Demo 2, fan-out |
| [`05-demo5-multiapp.yaml`](.demo/05-demo5-multiapp.yaml) | Demo 5, multi-app |

Two things to know before you rely on them.

**DemoTime does not send the requests.** Each act opens the right `.http` file and highlights the request, and you click REST Client's Send Request link above it. A scene whose title starts with SEND is waiting for you.

**Three terminals, by name.** `00-setup` starts all of them: `aspire-run` holds the application, `aspire-logs` follows the engineering log and is the panel the acts reveal, and `aspire-cmd` is where demo 4's stop and start run. `aspire run` prints only a status table, not the application's log lines, which is why the follow terminal exists.

**Every demo ends in the Diagrid console.** The last scene of each act opens that demo's workflow in the console, so the run you just drove from the terminal is also visible on the managed side: `JumpWorkflow` for demos 1 and 4, `AuthorizedJumpWorkflow` for demo 3, `PreJumpChecksWorkflow` for demo 2 and `MultiAppJumpWorkflow` for demo 5. Demo 1 opens the apps page first, and demo 5 closes on the list of every workflow name. These are live pages, which is why `00-setup` opens the console at the end for you to log in before the stream. One thing they will not show: activity inputs and outputs are withheld at the organization's data-sharing level, so demo 5's proof, the officer's name, stays in the `navigation` log and the `course` field.

**The acts have not been rehearsed.** They were written and checked without running DemoTime itself: every request in `http/` was sent against the live app, every `aspire` command in an act was run, and a script checked that each act parses, uses real DemoTime actions, avoids anything macOS-only, and that every highlight anchor occurs exactly once in the file it points at. What none of that proves is that the acts behave in the editor. [`docs/rehearsal.md`](docs/rehearsal.md) is the pass that would prove it.

## Run of show

This section is for the presenter, and it is the fallback if DemoTime misbehaves on the day. Driving the demos from the acts is described above.

The order is chaining, crash and recover, human in the loop, fan-out, multi-app, which is demos 1, 4, 3, 2, 5. Start `aspire run` before the stream. Keep one browser tab on the dashboard Resources page and a terminal for `curl`, or send the requests from the files in [`http/`](http).

For demo 4, watch the dashboard Console logs page for `engineering` for the line `Commander Lindqvist brings the warp core up`, then stop the app. On one timed run the line appeared 2.4 seconds after the POST and the stop landed at 3.9 seconds, so there is roughly a second and a half between the cue and the stop. That run detected the cue by polling `aspire logs`, not by a person reading the dashboard, so treat the number as the earliest the line exists rather than when you will see it. Stopping before the line appears loses the proof.

On Windows PowerShell, use `curl.exe` instead of `curl`, or send the requests from the `http/` files. In PowerShell 5.1 `curl` is an alias that does not take these arguments.

Check that `navigation` shows `Running`, because a stopped `navigation` makes demo 5 look broken: the run sits at `RUNNING` with `error: null` and nothing says why. If that happens mid-demo, start `navigation` and the same run finishes on its own about 20 seconds later. You do not have to start the demo again.

| Demo | Do | Say | Point at |
|---|---|---|---|
| 1 | `POST /jumps`, then poll | "A jump is four steps in a row. Each step is an activity, and the workflow is the code that calls them." | The four officer lines in the `engineering` console |
| 4 | `POST /jumps`. Wait for the warp core line, stop `engineering`, wait about 5 seconds, start it, poll | "The app is gone. The workflow is not. Its state is in Diagrid." | The course plotted once, the warp core charged twice. Explain why: at least once. The restart prints the "already registered" warnings (see above and the Known noise note in the demo 4 doc). Keep the console scrolled to the bottom and carry on |
| 3 | `POST /jumps/authorized`, poll, then `POST .../authorize` | "The workflow is waiting for the captain. It is not holding a thread or a connection." | `RUNNING` while parked, `Approved` after the call. Send the authorize call within 2 minutes of the start |
| 2 | `POST /prejump-checks`, poll | "Four checks at once. Sixteen seconds one after the other, about seven this way." | The checks starting together in the console |
| 5 | `POST /jumps/multi-app`, poll | "The workflow lives in engineering. Its first step runs in a different app." | The officer's name in the `navigation` console and the `course` field. Not the Diagrid console |

Demo 4 step by step. After step 4 the restart prints the startup warnings in the console. Stay at the bottom of the console and carry on, since the warnings are the known noise from the startup note above. Do not click stop until the `aspire logs` terminal shows the line starting `Commander Lindqvist brings the warp core up`. That line appears about 2 seconds after the POST, and the warp core step then runs for 6 seconds.

1. With `aspire logs engineering -t -f -n 1` already running in a second terminal, send `POST /jumps` and copy the `instanceId`.
2. When the warp core line appears in that terminal, click stop on the `engineering` row of the Resources page. Or run `aspire resource engineering stop`.
3. Wait about 5 seconds. Do not poll while the app is stopped, because the connection is refused.
4. Click start on the same row, or run `aspire resource engineering start`.
5. Poll `GET /jumps/<instanceId>`. In the runs I did it showed `COMPLETED` 10 to 15 seconds after the restart.

If it does not complete, the recovery steps in [`docs/demo-4-crash-and-recover.md`](docs/demo-4-crash-and-recover.md) apply. They were not rehearsed.

## Clean up

Stop the apps with Ctrl-C in the terminal running `aspire run`. That leaves the Diagrid project behind. When you are done with the demos, remove it:

```bash
diagrid project delete meridian-jump
```

On the free tier a leftover `meridian-jump` can block the next project you want to create.

## Links

- [Dapr Workflow documentation](https://docs.dapr.io/developing-applications/building-blocks/workflow/)
- [Diagrid free tier](https://www.diagrid.io/pricing)
- [Dapr University](https://www.diagrid.io/dapr-university)
