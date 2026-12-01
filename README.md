# Dapr Workflow with Aspire and Diagrid

Five short demos of durable execution with Dapr Workflow, .NET Aspire and Diagrid.

The story is a starship called Meridian. A jump to a new destination is a workflow: plot a course, charge the warp core, align the sensors, engage. Each demo shows one thing a workflow does for you.

| Demo | What it shows | Workflow | Instructions |
|---|---|---|---|
| 1. Chaining | Four activities, one after the other | `JumpWorkflow` | [docs/demo-1-chaining.md](docs/demo-1-chaining.md) |
| 2. Fan-out | Four checks at once, then one summary | `PreJumpChecksWorkflow` | [docs/demo-2-fan-out.md](docs/demo-2-fan-out.md) |
| 3. Human in the loop | The workflow waits for an approval | `AuthorizedJumpWorkflow` | [docs/demo-3-human-in-the-loop.md](docs/demo-3-human-in-the-loop.md) |
| 4. Crash and recover | Stop the app mid-run, start it again, and the run finishes | `JumpWorkflow` | [docs/demo-4-crash-and-recover.md](docs/demo-4-crash-and-recover.md) |
| 5. Multi-app | One activity runs in a different app | `MultiAppJumpWorkflow` | [docs/demo-5-multi-app.md](docs/demo-5-multi-app.md) |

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
- The Aspire AppHost starts both apps and connects them to a Diagrid project called `meridian-jump`. The workflow state lives in Diagrid, not in the apps.

## Prerequisites

- A [Diagrid account](https://www.diagrid.io/pricing), with an organization you can create projects in. The free tier is enough.
- [.NET SDK 10](https://dotnet.microsoft.com/download).
- The [Aspire CLI](https://aspire.dev). The demos were tested with Aspire CLI 13.6.0.
- The [Diagrid CLI](https://docs.diagrid.io), version 1.85.0 or later.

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

- Open [`demos.http`](demos.http) in VS Code with the [REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client) extension. It has every request, and each poll picks up the `instanceId` from the request before it.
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

## Good to know

- `aspire describe` prints the `DAPR_API_TOKEN` and an OTLP key in plain text. Don't share its output. To look at a resource, use the **Resources** page in the dashboard instead.
- At startup, both apps log a warning for every workflow and activity: `warn: Dapr.Workflow.Worker.WorkflowsFactory ... '<name>' is already registered`. You can ignore it; the demos work as expected.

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
