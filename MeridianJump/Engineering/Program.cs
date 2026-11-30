using System.Text.Json;
using Dapr.Workflow;
using Engineering.Activities;
using Engineering.Models;
using Engineering.Workflows;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddDaprWorkflow(options =>
{
    options.RegisterWorkflow<JumpWorkflow>();
    options.RegisterActivity<PlotCourseActivity>();
    options.RegisterActivity<ChargeWarpCoreActivity>();
    options.RegisterActivity<AlignSensorArrayActivity>();
    options.RegisterActivity<EngageJumpActivity>();
    options.RegisterWorkflow<AuthorizedJumpWorkflow>();
    options.RegisterActivity<RequestAuthorizationActivity>();
    options.RegisterActivity<AbortJumpActivity>();
    options.RegisterWorkflow<PreJumpChecksWorkflow>();
    options.RegisterActivity<CheckSubsystemActivity>();
    options.RegisterActivity<SummarizeChecksActivity>();
    options.RegisterWorkflow<MultiAppJumpWorkflow>();
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("healthy"));

// endpoints

app.MapPost("/prejump-checks", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(PreJumpChecksWorkflow), null, order);
    return Results.Accepted($"/jumps/{instanceId}", new { instanceId });
});

app.MapPost("/jumps/authorized", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(AuthorizedJumpWorkflow), null, order);
    return Results.Accepted($"/jumps/{instanceId}", new { instanceId });
});

app.MapPost("/jumps/{id}/authorize", async (string id, bool? approved, DaprWorkflowClient client, ILogger<Program> logger) =>
{
    var state = await client.GetWorkflowStateAsync(id, getInputsAndOutputs: false);
    if (state is null || !state.Exists)
    {
        return Results.NotFound(new { error = $"No jump with instance id '{id}'." });
    }

    // Pending counts as raisable: an instance can sit there between the schedule call and the
    // worker picking it up. This arm is defensive. I never caught an instance in that state,
    // and an event raised before the workflow reaches its wait is expected to be buffered
    // rather than lost, which I also did not verify.
    if (state.RuntimeStatus is not (WorkflowRuntimeStatus.Running or WorkflowRuntimeStatus.Pending))
    {
        return Results.Conflict(new { error = $"Jump '{id}' is already {state.RuntimeStatus.ToString().ToLowerInvariant()}, nothing left to authorise." });
    }

    try
    {
        var decision = new JumpAuthorization("Ilsa Varn", "", approved ?? true);
        await client.RaiseEventAsync(id, AuthorizedJumpWorkflow.EventName, decision);
    }
    catch (Exception ex)
    {
        // Usually the instance finished between the status check and the raise (a double click),
        // but a sidecar or connection failure lands here too. Log it, or the 409 is the only
        // trace a real outage leaves.
        logger.LogWarning(ex, "Raising '{EventName}' on jump '{InstanceId}' failed.", AuthorizedJumpWorkflow.EventName, id);
        return Results.Conflict(new { error = $"Jump '{id}' could not take the authorisation, it has probably just finished." });
    }

    return Results.Accepted($"/jumps/{id}", new { instanceId = id, authorized = approved ?? true });
});

app.MapPost("/jumps/multi-app", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(MultiAppJumpWorkflow), null, order);
    return Results.Accepted($"/jumps/{instanceId}", new { instanceId });
});

app.MapPost("/jumps", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(JumpWorkflow), null, order);
    return Results.Accepted($"/jumps/{instanceId}", new { instanceId });
});

app.MapGet("/jumps/{id}", async (string id, DaprWorkflowClient client, ILogger<Program> logger) =>
{
    var state = await client.GetWorkflowStateAsync(id, getInputsAndOutputs: true);
    if (state is null || !state.Exists)
    {
        return Results.NotFound(new { error = $"No jump with instance id '{id}'." });
    }

    // Output is read untyped so any workflow's result passes through, and only for
    // Completed instances: a terminated or failed instance has no usable output.
    object? output = null;
    if (state.RuntimeStatus == WorkflowRuntimeStatus.Completed)
    {
        try
        {
            output = state.ReadOutputAs<JsonElement>();
        }
        catch (Exception ex)
        {
            // Without this line a completed run with an unreadable output looks the same as
            // one that returned nothing.
            logger.LogWarning(ex, "Reading the output of jump '{InstanceId}' failed.", id);
            output = null;
        }
    }

    return Results.Ok(new
    {
        instanceId = id,
        status = state.RuntimeStatus.ToString().ToUpperInvariant(),
        output,
        error = state.RuntimeStatus == WorkflowRuntimeStatus.Failed ? state.FailureDetails?.ErrorMessage : null
    });
});

app.Run();
