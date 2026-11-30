using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;

namespace Engineering.Workflows;

public class AuthorizedJumpWorkflow : Workflow<JumpOrder, AuthorizedJumpResult>
{
    public const string EventName = "JumpAuthorized";

    // The committed timeout. Shipped value is 2 minutes.
    public static readonly TimeSpan AuthorizationTimeout = TimeSpan.FromMinutes(2);

    public override async Task<AuthorizedJumpResult> RunAsync(WorkflowContext context, JumpOrder order)
    {
        var logger = context.CreateReplaySafeLogger<AuthorizedJumpWorkflow>();
        logger.LogInformation("Jump to {Destination} ordered for stardate {Stardate}.", order.Destination, order.Stardate);

        var course = await context.CallActivityAsync<string>(nameof(PlotCourseActivity), order);
        await context.CallActivityAsync<string>(nameof(RequestAuthorizationActivity), order);

        logger.LogInformation("The workflow now waits for Captain Varn, up to {Timeout}.", AuthorizationTimeout);

        JumpAuthorization? decision = null;
        try
        {
            // Durable timer under the hood: survives restarts, never Task.Delay.
            decision = await context.WaitForExternalEventAsync<JumpAuthorization>(EventName, AuthorizationTimeout);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            logger.LogInformation("No word from Captain Varn within {Timeout}.", AuthorizationTimeout);
        }

        if (decision is null)
        {
            var aborted = await context.CallActivityAsync<string>(nameof(AbortJumpActivity), "no authorisation arrived in time");
            return new AuthorizedJumpResult(order.Destination, order.Stardate, course, "TimedOut", aborted);
        }

        if (!decision.Approved)
        {
            var aborted = await context.CallActivityAsync<string>(nameof(AbortJumpActivity), $"Captain {decision.Officer} refused the jump");
            return new AuthorizedJumpResult(order.Destination, order.Stardate, course, "Refused", aborted);
        }

        var engaged = await context.CallActivityAsync<string>(nameof(EngageJumpActivity), "Authorisation granted for the jump");
        return new AuthorizedJumpResult(order.Destination, order.Stardate, course, "Approved",
            $"{engaged}, authorised by Captain {decision.Officer}");
    }
}
