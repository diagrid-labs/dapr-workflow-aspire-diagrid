# Demo 1: chaining

`JumpWorkflow` runs four activities, one after the other. A workflow is ordinary code that calls activities in sequence, and the result of each step is recorded.

Start the apps first, as the [README](../README.md#run-the-apps) describes.

## Steps

1. Start a jump:

   ```bash
   curl -X POST localhost:5301/jumps -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Copy the `instanceId` from the response.

2. Check on the run. Repeat this a few times: it shows `RUNNING`, then `COMPLETED` with the output.

   ```bash
   curl localhost:5301/jumps/<instanceId>
   ```

## What to look for

Watch the `engineering` console in the Aspire dashboard. Four officers each do one step, in order:

1. plot the course;
2. charge the warp core;
3. align the sensor array;
4. engage the jump.

The run takes about 14 seconds.
