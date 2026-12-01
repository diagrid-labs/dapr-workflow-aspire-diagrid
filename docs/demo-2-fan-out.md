# Demo 2: fan-out

`PreJumpChecksWorkflow` starts four subsystem checks at once, waits for all of them, then hands the reports to one summary activity. Because the workflow starts every activity before it awaits any of them, they run in parallel, and the run takes as long as the slowest check.

Start the apps first, as the [README](../README.md#run-the-apps) describes.

## Steps

1. Start the checks:

   ```bash
   curl -X POST localhost:5301/prejump-checks -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Copy the `instanceId` from the response.

2. Check on the run until it shows `COMPLETED`:

   ```bash
   curl localhost:5301/jumps/<instanceId>
   ```

## What to look for

- In the `engineering` console, the four checks start together.
- The run takes about 7 seconds. The same checks one after the other would take 16.
- The output holds the summary of all four reports.
