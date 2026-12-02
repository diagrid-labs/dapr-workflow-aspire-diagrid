using System.Text.RegularExpressions;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using CommunityToolkit.Aspire.Hosting.Dapr;
using Diagrid.Aspire.Hosting;
using MeridianJump.AppHost;

namespace MeridianJump.Tests;

/// <summary>
///     These build the distributed application model and never run it: no DCP, no process, no Diagrid CLI.
///     They call the same <see cref="DemoWiring" /> the AppHost calls, so the shape asserted here is the shape
///     that runs under either position of the USE_DIAGRID switch.
/// </summary>
public class AppHostShapeTests
{
    private static (IDistributedApplicationBuilder Builder,
                    IResourceBuilder<DotnetProjectResource> Engineering,
                    IResourceBuilder<DotnetProjectResource> Navigation) Build(bool useDiagrid)
    {
        var builder = NewBuilder();
        var (engineering, navigation) = DemoWiring.Configure(builder, useDiagrid);
        return (builder, engineering, navigation);
    }

    /// <summary>
    ///     The AppHost directory is handed over explicitly so the relative project paths and the Resources
    ///     directory inside <see cref="DemoWiring" /> resolve against the real AppHost, not the test bin folder.
    /// </summary>
    private static IDistributedApplicationBuilder NewBuilder()
        => DistributedApplication.CreateBuilder(new DistributedApplicationOptions
        {
            Args = [],
            ProjectDirectory = RepoFile("AppHost"),
        });

    /// <param name="value">
    ///     The USE_DIAGRID value to put in configuration, or null for no value at all. Writing through the
    ///     configuration root sets the key in every provider, so an ambient USE_DIAGRID environment variable on
    ///     a developer machine or on a CI runner cannot change what these tests see.
    /// </param>
    private static IDistributedApplicationBuilder BuilderWith(string? value)
    {
        var builder = NewBuilder();
        builder.Configuration["USE_DIAGRID"] = value;
        return builder;
    }

    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MeridianJump.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine([dir.FullName, .. parts]);
    }

    private static DaprSidecarOptions SidecarOptions(IResourceBuilder<DotnetProjectResource> project)
    {
        var sidecar = Assert.Single(project.Resource.Annotations.OfType<DaprSidecarAnnotation>());
        var options = Assert.Single(((IResource)sidecar.Sidecar).Annotations.OfType<DaprSidecarOptionsAnnotation>());
        return Assert.IsType<DaprSidecarOptions>(options.Options);
    }

    private static string ComponentNameIn(string yamlPath)
    {
        var match = Regex.Match(File.ReadAllText(yamlPath), @"(?m)^metadata:\s*\r?\n\s+name:\s*(\S+)", RegexOptions.CultureInvariant);
        Assert.True(match.Success, $"no metadata.name in {yamlPath}");
        return match.Groups[1].Value;
    }

    // Mutation: wire only one of the two projects, or move one inside the if/else -> one of the two rows fails.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Both_switch_positions_produce_both_apps(bool useDiagrid)
    {
        var (builder, engineering, navigation) = Build(useDiagrid);

        Assert.Contains(builder.Resources, r => r.Name == DemoWiring.EngineeringAppId);
        Assert.Contains(builder.Resources, r => r.Name == DemoWiring.NavigationAppId);
        Assert.Equal(DemoWiring.EngineeringAppId, engineering.Resource.Name);
        Assert.Equal(DemoWiring.NavigationAppId, navigation.Resource.Name);
    }

    // Mutation: drop the if/else and always wire one side -> one of the two rows fails.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_the_diagrid_branch_creates_a_diagrid_project(bool useDiagrid)
    {
        var (builder, engineering, navigation) = Build(useDiagrid);

        Assert.Equal(useDiagrid, builder.Resources.Any(r => r is DiagridProject));

        foreach (var project in new[] { engineering, navigation })
        {
            Assert.Equal(!useDiagrid, project.Resource.Annotations.OfType<DaprSidecarAnnotation>().Any());
        }
    }

    // Demo 5 crosses from engineering to navigation by app id, so the two sidecar app ids are not cosmetic:
    // MultiAppJumpWorkflow hard-codes the target. Mutation: rename either app id in DemoWiring, or change the
    // TargetAppId in the workflow, and the two stop agreeing.
    [Fact]
    public void Dapr_app_ids_are_the_names_demo_5_depends_on()
    {
        var (_, engineering, navigation) = Build(false);

        Assert.Equal("engineering", SidecarOptions(engineering).AppId);
        Assert.Equal("navigation", SidecarOptions(navigation).AppId);
        Assert.Equal("engineering", DemoWiring.EngineeringAppId);
        Assert.Equal("navigation", DemoWiring.NavigationAppId);

        var workflow = File.ReadAllText(RepoFile("Engineering", "Workflows", "MultiAppJumpWorkflow.cs"));
        Assert.Contains($"TargetAppId: \"{DemoWiring.NavigationAppId}\"", workflow, StringComparison.Ordinal);
    }

    // The sidecar's app port is resolved from the endpoint this names. The toolkit falls back to an endpoint
    // called "http", which neither project has, and then starts daprd with no --app-port at all, so an unset
    // AppEndpoint fails silently. Asserted against the endpoint the project really carries, not against a
    // literal, so renaming the endpoint in one place and not the other fails here too.
    // Mutation: drop AppEndpoint from DaprSidecarOptions, or rename the "api" endpoint.
    [Fact]
    public void The_sidecar_app_endpoint_names_an_endpoint_the_project_has()
    {
        var (_, engineering, navigation) = Build(false);

        foreach (var project in new[] { engineering, navigation })
        {
            var appEndpoint = SidecarOptions(project).AppEndpoint;
            Assert.Equal("api", appEndpoint);
            Assert.Contains(project.Resource.Annotations.OfType<EndpointAnnotation>(), e => e.Name == appEndpoint);
        }
    }

    // The ports are in the http/ files, in docs/demo-*.md and in the presenter's muscle memory, so they are
    // part of the demo rather than an implementation detail. Asserted here, on the declaration, because the
    // end-to-end tests run under a testing host that hands out a port of its own and so cannot see these.
    // Mutation: change either port, or drop the explicit port and let Aspire allocate one.
    [Fact]
    public void The_apps_declare_the_ports_the_demos_are_presented_on()
    {
        var (_, engineering, navigation) = Build(false);

        foreach (var (project, port) in new[] { (engineering, 5301), (navigation, 5302) })
        {
            var endpoint = Assert.Single(project.Resource.Annotations.OfType<EndpointAnnotation>(), e => e.Name == "api");
            Assert.Equal(port, endpoint.Port);
        }
    }

    // --resources-path replaces ~/.dapr/components rather than adding to it, so this file is the only component
    // the sidecar loads and it has to be complete on its own. Mutation: drop actorStateStore, rename the
    // component, or point ResourcesPaths somewhere else.
    [Fact]
    public void The_state_store_component_is_an_actor_state_store_the_sidecar_can_find()
    {
        var (_, engineering, navigation) = Build(false);

        foreach (var project in new[] { engineering, navigation })
        {
            var resourcesPath = Assert.Single(SidecarOptions(project).ResourcesPaths!);
            var yamlPath = Path.Combine(resourcesPath, "statestore.yaml");
            Assert.True(File.Exists(yamlPath), $"no state store component at {yamlPath}");

            var yaml = File.ReadAllText(yamlPath);
            Assert.Equal(DemoWiring.StateStoreName, ComponentNameIn(yamlPath));
            // state.redis, not state.in-memory: demo 4 restarts the app and the run has to survive it. An
            // in-memory store takes actorStateStore: "true" just as happily, so the flag below does not
            // pin this and the type has to be asserted outright.
            Assert.Contains("type: state.redis", yaml, StringComparison.Ordinal);
            Assert.Matches(@"(?m)^\s*-\s*name:\s*actorStateStore\s*\r?\n\s*value:\s*""true""\s*$", yaml);
        }
    }

    // Review Focus 1: the demo is presented against Diagrid, so an absent switch must not quietly reroute the
    // presenter to a local sidecar. Mutation: GetValue<bool>("USE_DIAGRID") with its false default.
    [Fact]
    public void Unset_use_diagrid_wires_diagrid()
    {
        var builder = BuilderWith(null);

        Assert.True(DemoWiring.UseDiagrid(builder));

        DemoWiring.Configure(builder, DemoWiring.UseDiagrid(builder));
        Assert.Contains(builder.Resources, r => r is DiagridProject);
    }

    // Review Focus 2: a value that is not a bool must not flip the stream to Dapr either. Mutation: any parse
    // that treats "not true" as false.
    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    [InlineData("")]
    public void Unparseable_use_diagrid_wires_diagrid(string value)
    {
        Assert.True(DemoWiring.UseDiagrid(BuilderWith(value)));
    }

    // The switch still has to switch. Without this row, a UseDiagrid that always returns true passes every
    // other test here. Mutation: ignore USE_DIAGRID entirely.
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    public void The_use_diagrid_setting_selects_the_side(string value, bool expectDiagrid)
    {
        var builder = BuilderWith(value);

        Assert.Equal(expectDiagrid, DemoWiring.UseDiagrid(builder));

        DemoWiring.Configure(builder, DemoWiring.UseDiagrid(builder));
        Assert.Equal(expectDiagrid, builder.Resources.Any(r => r is DiagridProject));
    }
}
