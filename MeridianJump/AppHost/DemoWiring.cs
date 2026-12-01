using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using CommunityToolkit.Aspire.Hosting.Dapr;
using Diagrid.Aspire.Hosting;

namespace MeridianJump.AppHost;

/// <summary>
///     The one place the USE_DIAGRID switch lives. AppHost.cs calls it and so do the tests, so the shape the
///     tests assert is the shape that runs. Neither branch touches the two apps: Engineering and Navigation
///     use the Dapr SDK and know nothing about which runtime is behind the sidecar, which is the point of the
///     demo.
/// </summary>
public static class DemoWiring
{
    public const string ProjectName = "meridian-jump";

    /// <summary>
    ///     Demo 5 crosses app boundaries by app id: MultiAppJumpWorkflow asks for
    ///     <c>WorkflowTaskOptions(TargetAppId: "navigation")</c>. These two names are what makes that resolve,
    ///     on Diagrid and on open source Dapr alike.
    /// </summary>
    public const string EngineeringAppId = "engineering";

    /// <inheritdoc cref="EngineeringAppId" />
    public const string NavigationAppId = "navigation";

    /// <summary>
    ///     The name of the state store component in <c>Resources/statestore.yaml</c>. Only the Dapr branch
    ///     loads it; on the Diagrid branch the managed workflow store plays the same part.
    /// </summary>
    public const string StateStoreName = "statestore";

    public static (IResourceBuilder<DotnetProjectResource> Engineering, IResourceBuilder<DotnetProjectResource> Navigation) Configure(
        IDistributedApplicationBuilder builder,
        bool useDiagrid)
    {
        var engineering = builder.AddDotnetProject(EngineeringAppId, "../Engineering/Engineering.csproj")
                                 .WithHttpEndpoint(port: 5301, name: "api");

        var navigation = builder.AddDotnetProject(NavigationAppId, "../Navigation/Navigation.csproj")
                                .WithHttpEndpoint(port: 5302, name: "api");

        if (useDiagrid)
        {
            var diagrid = builder.AddDiagridProject(ProjectName, new() { EnableManagedWorkflow = true });

            engineering.WithDiagridApp(diagrid);
            navigation.WithDiagridApp(diagrid);
        }
        else
        {
            builder.AddDapr();

            var resourcesPath = Path.Combine(builder.AppHostDirectory, "Resources");

            engineering.WithDaprSidecar(DaprSidecar(EngineeringAppId, resourcesPath));
            navigation.WithDaprSidecar(DaprSidecar(NavigationAppId, resourcesPath));
        }

        return (engineering, navigation);
    }

    /// <summary>
    ///     Reads the switch. Absent or unparseable means Diagrid, because that is the path the demo is
    ///     presented on: a typo in the variable must not quietly reroute a live demo to a local sidecar. That
    ///     rules out <c>GetValue&lt;bool&gt;</c>, whose default for both cases is false.
    /// </summary>
    public static bool UseDiagrid(IDistributedApplicationBuilder builder)
        => !bool.TryParse(builder.Configuration["USE_DIAGRID"], out var useDiagrid) || useDiagrid;

    /// <remarks>
    ///     No scheduler or placement address: CommunityToolkit.Aspire.Hosting.Dapr passes
    ///     <c>--scheduler-host-address localhost:6060</c> and <c>--placement-host-address localhost:6050</c>
    ///     itself, which is where <c>dapr init</c> puts them.
    ///     <para>
    ///         AppEndpoint names the endpoint the sidecar calls back on. Without it the toolkit looks for an
    ///         endpoint called "http", finds none here, and starts daprd with no --app-port at all, which
    ///         breaks the sidecar-to-app direction demo 5 needs. Naming the endpoint rather than pinning
    ///         AppPort keeps the port resolved from the model, so a run with reassigned ports still agrees.
    ///     </para>
    /// </remarks>
    private static DaprSidecarOptions DaprSidecar(string appId, string resourcesPath) => new()
    {
        AppId = appId,
        AppEndpoint = "api",
        ResourcesPaths = [resourcesPath],
    };
}
