# Demo 3: human in the loop

`AuthorizedJumpWorkflow` plots a course, then waits until the captain authorizes the jump. A workflow can wait for an outside event, with a durable timer that limits how long it waits. While it waits, it doesn't hold a thread or a connection.

Start the apps first, as the [README](../README.md#run-the-apps) describes.

## Approve a jump

1. Start an authorized jump:

   ```bash
   curl -X POST localhost:5301/jumps/authorized -H 'content-type: application/json' -d '{"destination":"Vesper Reach","stardate":"4821.3"}'
   ```

   Copy the `instanceId` from the response.

2. Check on the run. It shows `RUNNING` while the workflow waits:

   ```bash
   curl localhost:5301/jumps/<instanceId>
   ```

3. Authorize the jump within 2 minutes of starting it:

   ```bash
   curl -X POST localhost:5301/jumps/<instanceId>/authorize
   ```

4. Check on the run again. It shows `COMPLETED`, with the outcome `Approved`.

## Refuse a jump

Start another authorized jump, then send the authorization with `?approved=false`:

```bash
curl -X POST "localhost:5301/jumps/<instanceId>/authorize?approved=false"
```

The run shows `COMPLETED`, with the outcome `Refused`.

## Let it time out

If no authorization arrives within 2 minutes, the workflow aborts the jump. The run shows `COMPLETED`, with the outcome `TimedOut` and the detail `Jump aborted: no authorisation arrived in time`.

This path was tested with the timer shortened to 20 seconds. The full 2-minute wait hasn't been timed.
