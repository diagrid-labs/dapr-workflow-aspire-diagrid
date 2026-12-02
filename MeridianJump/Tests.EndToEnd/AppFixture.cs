using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Diagrid.Aspire.Hosting;
using MeridianJump.AppHost;

namespace MeridianJump.Tests.EndToEnd;

/// <summary>
///     Starts the real AppHost with USE_DIAGRID off, so the demos are driven over real HTTP against open
///     source Dapr: the engineering and navigation apps, their daprd sidecars and the Redis state store that
///     <c>dapr init</c> stands up. Nothing here touches Diagrid.
///     <para>
///         The fixture is a collection fixture on purpose. Both apps bind fixed ports (5301 and 5302), so a
///         second AppHost started alongside this one would fail to bind. Every test class that drives the
///         demos joins <see cref="DemoCollection" /> and shares this one instance.
///     </para>
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    /// <summary>The port <see cref="DemoWiring" /> pins for the engineering app, and the one the http/ files use.</summary>
    public const int EngineeringPort = 5301;

    /// <inheritdoc cref="EngineeringPort" />
    public const int NavigationPort = 5302;

    public const string SkipReason =
        "Set DAPR_E2E_ENABLED to run the end-to-end demos. They need Docker and `dapr init`.";

    /// <summary>
    ///     Building and starting two .NET apps, two daprd sidecars and DCP from cold. Generous, because a
    ///     first run on a clean machine compiles both apps, but bounded: a stuck start fails rather than hangs.
    /// </summary>
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromMinutes(2);

    /// <summary>
    ///     How long the first request is given to land. The app is healthy before the tests run, but its
    ///     workflow worker still has to reach its sidecar, and the sidecar is a resource of its own.
    /// </summary>
    private static readonly TimeSpan ScheduleTimeout = TimeSpan.FromSeconds(90);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private DistributedApplication? _app;

    /// <summary>
    ///     The gate. Unset means a machine with no Docker and no <c>dapr init</c>, where every test in the
    ///     suite is skipped rather than failed, and where this fixture starts nothing at all.
    /// </summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DAPR_E2E_ENABLED"));

    /// <summary>The engineering app's HTTP API: every demo is driven through it.</summary>
    public HttpClient Engineering { get; } = new()
    {
        BaseAddress = new Uri($"http://localhost:{EngineeringPort}"),
        Timeout = TimeSpan.FromSeconds(30),
    };

    /// <summary>The running application, for tests that drive resources rather than HTTP (demo 4 stops and starts the app).</summary>
    public DistributedApplication App =>
        _app ?? throw new InvalidOperationException("The AppHost is not running. Is DAPR_E2E_ENABLED set?");

    public async Task InitializeAsync()
    {
        if (!Enabled)
        {
            return;
        }

        RequireFreePort(EngineeringPort);
        RequireFreePort(NavigationPort);

        using var cts = new CancellationTokenSource(StartupTimeout);

        try
        {
            // Both switches travel as command line arguments, because that is the one channel that reaches
            // the AppHost's own configuration. Setting them on the HostApplicationBuilderSettings handed to
            // the configureBuilder overload does not: the AppHost read USE_DIAGRID back as null and wired
            // Diagrid. Arguments also keep the switch out of the environment, so a run cannot leave
            // USE_DIAGRID behind for anything else on the machine.
            //
            // DcpPublisher:RandomizePorts is off because the testing builder turns it on, and a random port
            // would not be the 5301 that DemoWiring pins, the http/ files call and Engineering below talks
            // to. With it off the endpoints come up on 5301 and 5302, exactly as `aspire run` gives them.
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Program>(
                ["--USE_DIAGRID=false", "--DcpPublisher:RandomizePorts=false"],
                cts.Token);

            // The switch is load-bearing twice over: these tests assert open source Dapr behaviour, and a run
            // that quietly wired Diagrid would reach a real Diagrid project. Stop before that, not after.
            if (builder.Resources.Any(r => r is DiagridProject))
            {
                throw new InvalidOperationException(
                    "USE_DIAGRID=false did not reach the AppHost: the model holds a Diagrid project. These tests run against open source Dapr only.");
            }

            _app = await builder.BuildAsync(cts.Token);
            await _app.StartAsync(cts.Token);

            foreach (var appId in new[] { DemoWiring.EngineeringAppId, DemoWiring.NavigationAppId })
            {
                await _app.ResourceNotifications.WaitForResourceHealthyAsync(
                    appId, WaitBehavior.StopOnResourceUnavailable, cts.Token);
            }

            // The ports are asserted rather than assumed: RandomizePorts above is the only thing keeping
            // them at 5301 and 5302, and a silent change there would show up as a connection refused in
            // every test instead of here.
            RequireEndpointPort(DemoWiring.EngineeringAppId, EngineeringPort);
            RequireEndpointPort(DemoWiring.NavigationAppId, NavigationPort);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"The AppHost did not come up within {StartupTimeout.TotalMinutes:F0} minutes. Check that Docker and the `dapr init` containers are running.");
        }
    }

    public async Task DisposeAsync()
    {
        Engineering.Dispose();

        if (_app is null)
        {
            return;
        }

        // Ports 5301 and 5302 have to be free again when the run ends, so the stop is awaited rather than
        // left to the process exiting.
        using var cts = new CancellationTokenSource(ShutdownTimeout);
        try
        {
            await _app.StopAsync(cts.Token);
        }
        finally
        {
            await _app.DisposeAsync();
            _app = null;
        }
    }

    /// <summary>
    ///     Posts the jump order the http/ files use and returns the instance id. Retries while the app is
    ///     still wiring itself to its sidecar: the first POST after start can be refused or answered 500.
    /// </summary>
    public async Task<string> ScheduleAsync(string route)
    {
        var deadline = DateTime.UtcNow + ScheduleTimeout;
        var order = new { destination = "Vesper Reach", stardate = "4821.3" };
        string? lastFailure = null;

        while (true)
        {
            try
            {
                using var response = await Engineering.PostAsJsonAsync(route, order);
                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync();
                    using var document = JsonDocument.Parse(body);
                    var instanceId = Field(document.RootElement, "instanceId").GetString();
                    if (!string.IsNullOrWhiteSpace(instanceId))
                    {
                        return instanceId;
                    }

                    lastFailure = $"no instanceId in the response to POST {route}: {body}";
                }
                else
                {
                    lastFailure = $"POST {route} answered {(int)response.StatusCode} {response.ReasonPhrase}";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                lastFailure = $"POST {route} failed: {ex.Message}";
            }

            if (DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException(
                    $"The engineering app did not accept a jump within {ScheduleTimeout.TotalSeconds:F0} seconds. Last failure: {lastFailure}");
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>
    ///     Polls <c>GET /jumps/{id}</c> until the run reports <paramref name="expected" /> and returns the
    ///     whole response. A run that lands in another terminal state fails straight away instead of waiting
    ///     out the timeout.
    /// </summary>
    public async Task<JsonElement> WaitForStatusAsync(string instanceId, string expected, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        var seen = "(nothing yet)";

        while (true)
        {
            try
            {
                var body = await Engineering.GetStringAsync($"/jumps/{instanceId}");
                using var document = JsonDocument.Parse(body);
                var run = document.RootElement.Clone();
                seen = Field(run, "status").GetString() ?? "(no status)";

                if (string.Equals(seen, expected, StringComparison.OrdinalIgnoreCase))
                {
                    return run;
                }

                if (seen is "FAILED" or "TERMINATED")
                {
                    throw new InvalidOperationException(
                        $"Jump '{instanceId}' is {seen}, it will never reach {expected}. Response: {body}");
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                seen = $"(the app did not answer: {ex.Message})";
            }

            if (DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException(
                    $"Jump '{instanceId}' was still {seen} after {timeout.TotalSeconds:F0} seconds, waiting for {expected}.");
            }

            await Task.Delay(PollInterval);
        }
    }

    /// <summary>
    ///     Reads a property without caring about its casing, so a serializer that stops using camelCase
    ///     shows up as a failed assertion on the value rather than a missing property here.
    /// </summary>
    public static JsonElement Field(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        throw new InvalidOperationException($"No '{name}' in {element}.");
    }

    /// <summary>Reads a string property, failing loudly rather than returning null into an assertion.</summary>
    public static string Text(JsonElement element, string name)
        => Field(element, name).GetString()
           ?? throw new InvalidOperationException($"'{name}' in {element} is not a string.");

    /// <summary>Checks that a resource's "api" endpoint really came up on the port the demos use.</summary>
    private void RequireEndpointPort(string appId, int expected)
    {
        var endpoint = App.GetEndpoint(appId, "api");
        if (endpoint.Port != expected)
        {
            throw new InvalidOperationException(
                $"The {appId} app is listening on {endpoint}, not port {expected}. The http/ files and these tests both call {expected}; check that DCP port randomisation is still off.");
        }
    }

    /// <summary>
    ///     Review Focus 4. The AppHost pins 5301 and 5302, so a leftover `aspire run` makes the start fail in
    ///     a way that reads as a broken test. Name the port and the likely cause instead.
    /// </summary>
    private static void RequireFreePort(int port)
    {
        if (IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(endpoint => endpoint.Port == port))
        {
            throw new InvalidOperationException(
                $"Port {port} is already taken, and the AppHost pins it. An `aspire run` of MeridianJump is probably still going: stop it and run the tests again.");
        }
    }
}

/// <summary>
///     One AppHost for every demo test class. xunit never runs the classes in a collection side by side, so
///     the demos take turns on the one running application.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DemoCollection : ICollectionFixture<AppFixture>
{
    public const string Name = "MeridianJump demos";
}

/// <summary>
///     A <see cref="FactAttribute" /> that skips itself when <see cref="AppFixture.Enabled" /> is false.
///     Review Focus 3: a fresh clone with no Docker and no <c>dapr init</c> gets a green run with skips.
/// </summary>
public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute()
    {
        if (!AppFixture.Enabled)
        {
            Skip = AppFixture.SkipReason;
        }
    }
}
