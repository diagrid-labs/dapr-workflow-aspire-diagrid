using Dapr.Workflow;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// This app hosts one activity and no workflows. Engineering's workflow schedules it by name.
// The Dapr.Workflow source generator registers the activity.
builder.Services.AddDaprWorkflow();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("healthy"));

app.Run();
