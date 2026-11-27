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
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("healthy"));

// endpoints

app.MapPost("/jumps", async (JumpOrder? order, DaprWorkflowClient client) =>
{
    if (order is null || string.IsNullOrWhiteSpace(order.Destination))
    {
        return Results.BadRequest(new { error = "Destination is required." });
    }

    var instanceId = await client.ScheduleNewWorkflowAsync(nameof(JumpWorkflow), null, order);
    return Results.Accepted($"/jumps/{instanceId}", new { instanceId });
});

app.MapGet("/jumps/{id}", async (string id, DaprWorkflowClient client) =>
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
        try { output = state.ReadOutputAs<JsonElement>(); }
        catch (Exception) { output = null; }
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
