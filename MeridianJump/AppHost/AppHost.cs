using MeridianJump.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

DemoWiring.Configure(builder, DemoWiring.UseDiagrid(builder));

builder.Build().Run();

// The testing entry point. Keeps the generated Program class public so the end-to-end tests can start this
// AppHost in process.
public partial class Program;
