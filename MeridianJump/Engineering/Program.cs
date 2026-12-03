using System.Text.Json;
using Dapr.Workflow;
using Engineering.Models;
using Engineering.Workflows;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Workflows and activities are registered by the Dapr.Workflow source generator.
builder.Services.AddDaprWorkflow();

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

app.MapPost("/jumps/restricted-scan", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(RestrictedScanWorkflow), null, order);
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
