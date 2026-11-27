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

    return Results.Ok(new
    {
        instanceId = id,
        status = state.RuntimeStatus.ToString().ToUpperInvariant(),
        output = state.IsWorkflowCompleted ? state.ReadOutputAs<JumpResult>() : null
    });
});

app.Run();
