# Dapr Workflow with Aspire and Diagrid

Six short demos of durable execution with Dapr Workflow, .NET Aspire and Diagrid.

The story is a starship called Meridian. A jump to a new destination is a workflow: plot a course, charge the warp core, align the sensors, engage. Each demo shows one thing a workflow does for you.

| Demo | What it shows | Workflow | Instructions |
|---|---|---|---|
| 1. Chaining | Four activities, one after the other | `JumpWorkflow` | [docs/demo-1-chaining.md](docs/demo-1-chaining.md) |
| 2. Fan-out | Four checks at once, then one summary | `PreJumpChecksWorkflow` | [docs/demo-2-fan-out.md](docs/demo-2-fan-out.md) |
| 3. Human in the loop | The workflow waits for an approval | `AuthorizedJumpWorkflow` | [docs/demo-3-human-in-the-loop.md](docs/demo-3-human-in-the-loop.md) |
| 4. Crash and recover | Stop the app mid-run, start it again, and the run finishes | `JumpWorkflow` | [docs/demo-4-crash-and-recover.md](docs/demo-4-crash-and-recover.md) |
| 5. Multi-app | One activity runs in a different app | `MultiAppJumpWorkflow` | [docs/demo-5-multi-app.md](docs/demo-5-multi-app.md) |
| 6. Access policies | One cross-app call allowed, one refused. Needs Diagrid | `RestrictedScanWorkflow` | [docs/demo-6-access-policies.md](docs/demo-6-access-policies.md) |

## How it fits together

```mermaid
flowchart LR
    You[curl or http files] -->|HTTP| Eng[engineering :5301]
    AppHost[Aspire AppHost] -. starts .-> Eng
    AppHost -. starts .-> Nav[navigation :5302]
    Eng <-->|workflow state| Diagrid[(Diagrid project meridian-jump)]
    Nav <-->|activity work| Diagrid
```

- `engineering` hosts all five workflows and an HTTP API on port 5301.
- `navigation` is a second app on port 5302. Demos 5 and 6 use it.
- The Aspire AppHost starts both apps and connects them to a Diagrid project called `meridian-jump`. The workflow state lives in Diagrid, not in the apps.

## Prerequisites

- A [Diagrid account](https://www.diagrid.io/pricing), with an organization you can create projects in. The free tier is enough. (Demos 1 to 5 need neither the account nor the Diagrid CLI below — see [Run on open source Dapr instead](#run-on-open-source-dapr-instead). Demo 6 needs both.)
- [.NET SDK 10](https://dotnet.microsoft.com/download). `global.json` pins 10.0.400 or a later patch.
- [Docker](https://docs.docker.com/get-docker/) or another container runtime.
- The Dapr CLI 1.19.1, with the 1.19.2 runtime. If you have an older Dapr installed, start clean:

  ```bash
  dapr uninstall --all
  dapr init --runtime-version 1.19.2
  dapr --version
  ```

  `dapr --version` should show CLI version 1.19.1 and runtime version 1.19.2.
- The [Aspire CLI](https://aspire.dev), pinned to 17.0.0 (Aspire 13 CLIs can't run this AppHost). Install it with:

  ```bash
  curl -sSL https://aka.ms/aspire/get/install.sh | bash -s -- --version 17.0.0
  ```

  On Windows, in PowerShell:

  ```powershell
  & ([scriptblock]::Create((irm https://aka.ms/aspire/get/install.ps1))) -Version 17.0.0
  ```

  Check it with `aspire --version`.
- The [Diagrid CLI](https://docs.diagrid.io), version 1.85.0 or later. Demo 6 also needs a build with `diagrid apply` and workflow access policies; 1.149.0 is the version it was built and run on.

## Run the apps

1. Log in to Diagrid:

   ```bash
   diagrid login
   ```

2. Build the solution:

   ```bash
   dotnet build MeridianJump/MeridianJump.sln
   ```

3. Start the AppHost:

   ```bash
   cd MeridianJump/AppHost
   aspire run
   ```

4. Open the dashboard URL that `aspire run` prints. Wait until `engineering` and `navigation` both show `Running` on the **Resources** page.

On startup, the AppHost uses the Diagrid CLI to create the `meridian-jump` project, or to connect to it if it already exists. It registers `engineering` and `navigation` as apps in that project, with managed workflow enabled. The first run, which creates the project, can take longer than later runs.

## Run the demos

Each demo's page in the table above has its requests and what to look for. You can send the requests in two ways:

- Open that demo's file in [`http/`](http) in VS Code with the [REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client) extension. There is one file per demo, plus [`http/demo3-refusal.http`](http/demo3-refusal.http) for demo 3's refusal path, and each poll picks up the `instanceId` from the request before it. [`.vscode/extensions.json`](.vscode/extensions.json) recommends the extension on a fresh clone.
- Use the `curl` commands on the demo pages. They're written for bash. In Windows PowerShell, type `curl.exe` instead of `curl`.

Every demo takes the same request body:

```json
{ "destination": "Vesper Reach", "stardate": "4821.3" }
```

Each start request returns `202` with an `instanceId`. To check on a run, call `GET /jumps/{instanceId}`. It returns a `status` and, once the run has completed, an `output`:

| Status | Meaning |
|---|---|
| `PENDING` | The run is scheduled, and the app hasn't picked it up yet. |
| `RUNNING` | The run is in progress, or waiting. |
| `COMPLETED` | The run has finished, and `output` holds the result. |
| `FAILED` | The run stopped with an error. |

## Run on open source Dapr instead

The repo runs two ways. `USE_DIAGRID` decides which, and it defaults to true, so everything above is what you get without setting anything, and that is still how the demos are presented.

Demos 1 to 5 run either way. **Demo 6 is the exception**: `WorkflowAccessPolicy` is a Diagrid resource with no open source Dapr equivalent, so it needs an account. Dapr's nearest upstream feature, `Configuration.accessControl`, governs service invocation between apps rather than who may schedule a workflow or an activity.

Set it to false and the same solution runs against open source Dapr. The AppHost starts a local sidecar for each app instead of connecting them to a Diagrid project, so no Diagrid account, login or CLI is involved:

```bash
cd MeridianJump/AppHost
USE_DIAGRID=false aspire run
```

In Windows PowerShell:

```powershell
cd MeridianJump/AppHost
$env:USE_DIAGRID = "false"
aspire run
```

You still need the Dapr CLI and Docker from the prerequisites, with `dapr init` already run. The sidecars load one component, [`MeridianJump/AppHost/Resources/statestore.yaml`](MeridianJump/AppHost/Resources/statestore.yaml): Redis with `actorStateStore: "true"`. Dapr Workflow is built on actors and will not place them without a state store carrying that flag, and Redis rather than an in-memory store is what lets demo 4's run survive the restart.

Demos 1 to 5 work this way, demo 5 included. Demo 6 does not, and it is the only one that does not. Whether its activity in the `navigation` app would resolve on open source Dapr was an open question until it was run; it does, and the `course` field comes back as `Ensign Varga's course Vesper Reach-4821.3 laid in from Navigation`.

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs the demos that way on every pull request. The end-to-end tests start the AppHost with `USE_DIAGRID=false` and send the requests from [`http/`](http) over HTTP. Demo 4 is covered in full: the test stops `engineering` mid-jump and starts it again, then checks that the same `instanceId` reaches `COMPLETED` without a second request, and that the logs hold the warp core line at least twice and the course line exactly once. The job fails unless every end-to-end test ran and passed, so a suite that quietly skipped itself or lost tests cannot read as green. CI uses Dapr runtime 1.19.2 and CLI 1.19.1, the shared workflow's defaults.

CI never touches a Diagrid account. That is why the Diagrid side is still checked by hand, which is what [`docs/rehearsal.md`](docs/rehearsal.md) is for.

## Driving the demos with DemoTime

The demos are also scripted as [DemoTime](https://demotime.show) acts in [`.demo/`](.demo), so a live run is a list of steps rather than a set of things to remember. The slides the acts open are markdown in [`.demo/slides/`](.demo/slides), themed by `.demo/slides/theme.css`. Open the repo in VS Code, accept the two recommended extensions, then run the acts in the order they are numbered. `00-setup` goes first, before you present.

| Act | Demo |
| --- | --- |
| [`00-setup.yaml`](.demo/00-setup.yaml) | Starts the app and the log follow, and opens both logins. Run it before you present. |
| [`01-intro.yaml`](.demo/01-intro.yaml) | The opening: the problem, why durable execution, and what the demos show |
| [`02-demo1-chaining.yaml`](.demo/02-demo1-chaining.yaml) | Demo 1, chaining |
| [`03-demo2-fanout.yaml`](.demo/03-demo2-fanout.yaml) | Demo 2, fan-out |
| [`04-demo3-human.yaml`](.demo/04-demo3-human.yaml) | Demo 3, human in the loop |
| [`05-demo4-crash.yaml`](.demo/05-demo4-crash.yaml) | Demo 4, crash and recover |
| [`06-demo5-multiapp.yaml`](.demo/06-demo5-multiapp.yaml) | Demo 5, multi-app |
| [`07-demo6-access-policies.yaml`](.demo/07-demo6-access-policies.yaml) | Demo 6, access policies. Diagrid only |
| [`08-closing.yaml`](.demo/08-closing.yaml) | The closing: workflow versioning, and where to go next |
| [`09-reset.yaml`](.demo/09-reset.yaml) | Stops the app and the log follow, and leaves the AppHost folder. Run it after the demos. |

**DemoTime does not send the requests.** Each act opens the right file in [`http/`](http), and you click REST Client's Send Request link above the request. The files are short and nothing is highlighted, so the whole file stays readable. A scene whose title starts with SEND is waiting for you.

**Three terminals, by name.** `00-setup` starts all of them: `aspire-run` holds the application, `aspire-logs` follows the engineering log and is the panel the acts reveal, and `aspire-cmd` is where demo 4's stop and start run. `aspire run` prints only a status table, not the application's log lines, which is why the follow terminal exists.

**Every demo ends in the Diagrid console.** The last scene of each demo act opens that demo's workflow in the console, so the run you just drove is also visible on the managed side. Demo 1 opens on the apps page and demo 5 closes on the list of workflow names. These are live pages, which is why `00-setup` opens the console at the end for you to log in first. One thing they will not show: activity inputs and outputs are withheld at the organization's data-sharing level, so demo 5's proof, the officer's name, stays in the `navigation` log and the `course` field.

**The demo scenes have been run; the slides have not.** Marc drove the demo acts by hand from 1 December. The slide scenes that were added in front of them are new and unrehearsed. Beyond that: every request in `http/` was sent against the live app, every `aspire` command in an act was run, and [`scripts/validate-acts.py`](scripts/validate-acts.py) checked that each act parses, uses real DemoTime actions, avoids anything macOS-only, and that every file an act points at exists. What none of that proves is that the acts behave in the editor. [`docs/rehearsal.md`](docs/rehearsal.md) is the pass that would prove it.

## Good to know

- `aspire describe` prints the `DAPR_API_TOKEN` and an OTLP key in plain text. Don't share its output. To look at a resource, use the **Resources** page in the dashboard instead.
- The apps don't register their workflows and activities by hand. The Dapr.Workflow source generator does it, so there are no `is already registered` warnings at startup.

## Clean up

Stop the apps with Ctrl+C in the terminal that runs `aspire run`. The Diagrid project stays. When you've finished with the demos, delete it:

```bash
diagrid project delete meridian-jump
```

On the free tier, a leftover `meridian-jump` project can stop you from creating your next one.

## Learn more

- [Dapr Workflow documentation](https://docs.dapr.io/developing-applications/building-blocks/workflow/)
- [Diagrid documentation](https://docs.diagrid.io)
- [Dapr University](https://www.diagrid.io/dapr-university)
