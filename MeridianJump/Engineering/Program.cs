using Dapr.Workflow;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddDaprWorkflow(options =>
{
    // Workflow and activity registrations are added by the demo tasks.
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("healthy"));

// endpoints

app.Run();
