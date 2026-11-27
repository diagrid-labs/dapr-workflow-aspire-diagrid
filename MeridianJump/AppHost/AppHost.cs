using Diagrid.Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var diagrid = builder.AddDiagridProject("meridian-jump", new() { EnableManagedWorkflow = true });

builder.AddDotnetProject("engineering", "../Engineering/Engineering.csproj")
       .WithHttpEndpoint(port: 5301, name: "api")
       .WithDiagridApp(diagrid);

builder.Build().Run();
