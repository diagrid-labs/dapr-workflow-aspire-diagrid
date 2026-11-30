using Dapr.Workflow;
using Navigation.Activities;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// This app hosts one activity and no workflows. Engineering's workflow schedules it by name.
builder.Services.AddDaprWorkflow(options =>
{
    options.RegisterActivity<PlotCourseActivity>();
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("healthy"));

app.Run();
