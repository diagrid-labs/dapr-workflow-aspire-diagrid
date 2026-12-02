using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Diagrid.Aspire.Hosting;
using MeridianJump.AppHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeridianJump.Tests.EndToEnd;

/// <summary>
///     Starts the real AppHost with USE_DIAGRID off, so the demos are driven over real HTTP against open
///     source Dapr: the engineering and navigation apps, their daprd sidecars and the Redis state store that
///     <c>dapr init</c> stands up. Nothing here touches Diagrid.
///     <para>
///         The fixture is a collection fixture on purpose. Starting an AppHost is the expensive part of a
///         run, and demo 4 stops and starts a resource of it, which no other test can be running against.
///         Every test class that drives the demos joins <see cref="DemoCollection" /> and shares this one
///         instance.
///     </para>
///     <para>
///         The AppHost declares 5301 and 5302, but the testing builder hands out a port of its own, so
///         nothing here assumes a port number. <see cref="Engineering" /> is built from the endpoint the
///         running application resolved. That keeps the suite runnable while an `aspire run` holds 5301, and
///         keeps it from ever driving an app this fixture did not start. The declared numbers are asserted
///         in the AppHost shape tests, where it costs no process to do it.
///     </para>
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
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

    /// <summary>How long one request is given before it is treated as the app not answering.</summary>
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>How long a healthy resource is given to produce its first line of output.</summary>
    private static readonly TimeSpan FirstLogLineTimeout = TimeSpan.FromSeconds(3);

    private DistributedApplication? _app;
    private HttpClient? _engineering;
    private ResourceLogSink? _logs;

    /// <summary>
    ///     The gate. Unset means a machine with no Docker and no <c>dapr init</c>, where every test in the
    ///     suite is skipped rather than failed, and where this fixture starts nothing at all.
    /// </summary>
    public static bool Enabled => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DAPR_E2E_ENABLED"));

    /// <summary>
    ///     The engineering app's HTTP API: every demo is driven through it. Its base address comes from the
    ///     endpoint the running application resolved, so it can only ever reach the app this fixture started.
    /// </summary>
    public HttpClient Engineering =>
        _engineering ?? throw new InvalidOperationException("The AppHost is not running. Is DAPR_E2E_ENABLED set?");

    /// <summary>The running application, for tests that drive resources rather than HTTP (demo 4 stops and starts the app).</summary>
    public DistributedApplication App =>
        _app ?? throw new InvalidOperationException("The AppHost is not running. Is DAPR_E2E_ENABLED set?");

    public async ValueTask InitializeAsync()
    {
        if (!Enabled)
        {
            return;
        }

        using var cts = new CancellationTokenSource(StartupTimeout);

        try
        {
            // The switch travels as a command line argument, because that is the one channel that reaches
            // the AppHost's own configuration. Setting it on the HostApplicationBuilderSettings handed to
            // the configureBuilder overload does not: the AppHost read USE_DIAGRID back as null and wired
            // Diagrid. The command line provider is also added last, so this outranks an ambient USE_DIAGRID
            // environment variable on a developer machine or a CI runner, and leaves nothing behind.
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Program>(
                ["--USE_DIAGRID=false"],
                cts.Token);

            // The switch is load-bearing twice over: these tests assert open source Dapr behaviour, and a run
            // that quietly wired Diagrid would reach a real Diagrid project. Stop before that, not after.
            if (builder.Resources.Any(r => r is DiagridProject))
            {
                throw new InvalidOperationException(
                    "USE_DIAGRID=false did not reach the AppHost: the model holds a Diagrid project. These tests run against open source Dapr only.");
            }

            // Registered before the application is built, so the sink has every resource's output from the
            // first line. Demo 4 needs lines from before the point it restarts the app.
            _logs = new ResourceLogSink();
            builder.Services.AddSingleton<ILoggerProvider>(new ResourceLogProvider(_logs));

            _app = await builder.BuildAsync(cts.Token);
            await _app.StartAsync(cts.Token);

            foreach (var appId in new[] { DemoWiring.EngineeringAppId, DemoWiring.NavigationAppId })
            {
                await _app.ResourceNotifications.WaitForResourceHealthyAsync(
                    appId, WaitBehavior.StopOnResourceUnavailable, cts.Token);
            }

            await RequireLogsAsync(DemoWiring.EngineeringAppId);

            RefreshEngineering();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"The AppHost did not come up within {StartupTimeout.TotalMinutes:F0} minutes. Check that Docker and the `dapr init` containers are running.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        _engineering?.Dispose();
        _engineering = null;
        _logs = null;

        if (_app is null)
        {
            return;
        }

        // The ports and the sidecars have to be released when the run ends, so the stop is awaited rather
        // than left to the process exiting.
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
    ///     Points <see cref="Engineering" /> at the endpoint the running application resolves right now.
    ///     <para>
    ///         Called once at startup, and again by demo 4 after it has stopped and started the app. A
    ///         restarted resource is expected to come back on the port it already had, but if it ever did
    ///         not, a client built at startup would spend the rest of the test knocking on a closed port and
    ///         the failure would read as a workflow that never recovered. Re-reading the address costs
    ///         nothing and takes that reading off the table.
    ///     </para>
    /// </summary>
    public void RefreshEngineering()
    {
        var address = App.GetEndpoint(DemoWiring.EngineeringAppId, "api");
        if (_engineering is not null && _engineering.BaseAddress == address)
        {
            return;
        }

        _engineering?.Dispose();
        _engineering = new HttpClient { BaseAddress = address, Timeout = RequestTimeout };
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
                var (run, body) = await ReadRunAsync(instanceId);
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
    ///     Fails the whole run if the log sink is not being fed. The sink reads the AppHost's logging
    ///     pipeline rather than an API that would throw, so a renamed logger category in a future Aspire
    ///     would leave it quietly empty: every <see cref="LogWatch.WaitForAsync" /> would return false, and
    ///     demo 4 could stop the app at the wrong moment, or pass without having tested recovery at all.
    ///     <para>
    ///         Polled rather than counted once, because a resource can report healthy a moment before its
    ///         first line lands and a bare count would make this guard itself flaky.
    ///     </para>
    /// </summary>
    private async Task RequireLogsAsync(string resourceName)
    {
        var deadline = DateTime.UtcNow + FirstLogLineTimeout;

        while (_logs!.Count(resourceName) == 0)
        {
            if (DateTime.UtcNow >= deadline)
            {
                throw new InvalidOperationException(
                    $"The log sink received no {resourceName} output within {FirstLogLineTimeout.TotalSeconds:F0} seconds of the resource reporting healthy. Has Aspire changed the '{ResourceLogSink.CategoryPrefix}<resource>' logger category?");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    /// <summary>Reads the run's current status once, without polling.</summary>
    public async Task<string> StatusAsync(string instanceId)
    {
        var (run, _) = await ReadRunAsync(instanceId);
        return Field(run, "status").GetString() ?? "(no status)";
    }

    /// <summary>
    ///     One <c>GET /jumps/{id}</c>. A 404 means a wrong or purged instance id and will never come good,
    ///     so it throws straight away rather than being mistaken for the app not answering. A connection
    ///     failure is left to the caller to retry: demo 4 stops the app on purpose, and polling across that
    ///     gap is the point.
    /// </summary>
    private async Task<(JsonElement Run, string Body)> ReadRunAsync(string instanceId)
    {
        using var response = await Engineering.GetAsync($"/jumps/{instanceId}");
        var body = await response.Content.ReadAsStringAsync();

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"The engineering app has no jump '{instanceId}'. Response: {body}");
        }

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(body);
        return (document.RootElement.Clone(), body);
    }

    /// <summary>
    ///     Opens a watch on a resource's console output. Demo 4's proof is in the logs rather than in the
    ///     API output, and its restart has to land inside a particular activity, so the watch has to be
    ///     opened before the jump is scheduled: a watch reads from where it was opened.
    /// </summary>
    public LogWatch WatchLogs(string resourceName)
        => new(_logs ?? throw new InvalidOperationException("The AppHost is not running. Is DAPR_E2E_ENABLED set?"),
               resourceName);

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

}

/// <summary>
///     A bookmark into one resource's console output: the lines it has written since the watch was opened.
///     <para>
///         Opening a watch is free and starts nothing, because <see cref="ResourceLogSink" /> has been
///         collecting since the AppHost was built. A watch opened after a restart can still only see from
///         where it was opened, which is why demo 4 opens its watch before scheduling the jump.
///     </para>
/// </summary>
public sealed class LogWatch
{
    private readonly ResourceLogSink _sink;
    private readonly int _from;

    internal LogWatch(ResourceLogSink sink, string resourceName)
    {
        _sink = sink;
        ResourceName = resourceName;
        _from = sink.Count(resourceName);
    }

    public string ResourceName { get; }

    /// <summary>A snapshot of the lines written since this watch was opened. Safe to read at any time.</summary>
    public IReadOnlyList<string> Lines => _sink.Since(ResourceName, _from);

    public bool Contains(string fragment)
        => Lines.Any(line => line.Contains(fragment, StringComparison.Ordinal));

    /// <summary>
    ///     Waits for a line containing <paramref name="fragment" />. Returns false on timeout rather than
    ///     throwing, so a caller can say what the absence meant.
    /// </summary>
    public async Task<bool> WaitForAsync(string fragment, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (!Contains(fragment))
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return true;
    }
}

/// <summary>
///     Collects every resource's console output, keyed by resource name.
///     <para>
///         The obvious source for this is <see cref="ResourceLoggerService" />, and it does not work here:
///         under the testing host both <c>WatchAsync</c> and <c>GetAllAsync</c> returned nothing for
///         "engineering" while a jump was running and writing. The same lines do reach the AppHost's logging
///         pipeline, under the category <c>AppHost.Resources.&lt;resource&gt;</c>, which is where this reads
///         them from. Collecting from the moment the AppHost is built also means a watch opened later, or
///         after a restart, has a complete stream behind it.
///     </para>
/// </summary>
public sealed class ResourceLogSink
{
    internal const string CategoryPrefix = "AppHost.Resources.";

    private readonly Dictionary<string, List<string>> _byResource = new(StringComparer.OrdinalIgnoreCase);

    internal void Add(string resourceName, string line)
    {
        lock (_byResource)
        {
            if (!_byResource.TryGetValue(resourceName, out var lines))
            {
                _byResource[resourceName] = lines = [];
            }

            lines.Add(line);
        }
    }

    internal int Count(string resourceName)
    {
        lock (_byResource)
        {
            return _byResource.TryGetValue(resourceName, out var lines) ? lines.Count : 0;
        }
    }

    internal IReadOnlyList<string> Since(string resourceName, int from)
    {
        lock (_byResource)
        {
            if (!_byResource.TryGetValue(resourceName, out var lines) || from >= lines.Count)
            {
                return [];
            }

            return lines.GetRange(from, lines.Count - from);
        }
    }
}

/// <summary>Feeds <see cref="ResourceLogSink" /> from the AppHost's own logging pipeline.</summary>
internal sealed class ResourceLogProvider(ResourceLogSink sink) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName)
        => categoryName.StartsWith(ResourceLogSink.CategoryPrefix, StringComparison.Ordinal)
            ? new SinkLogger(sink, categoryName[ResourceLogSink.CategoryPrefix.Length..])
            : NullLogger.Instance;

    public void Dispose()
    {
    }

    private sealed class SinkLogger(ResourceLogSink sink, string resourceName) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                                Func<TState, Exception?, string> formatter)
            => sink.Add(resourceName, formatter(state, exception));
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
///     <para>
///         The caller-info parameters are what xunit v3 wants of a <see cref="FactAttribute" /> subclass
///         (xUnit3003): v3 carries a test's source file and line on the attribute itself, and a subclass
///         that does not pass them through leaves every test it marks without source information.
///     </para>
/// </summary>
public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute(
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        if (!AppFixture.Enabled)
        {
            Skip = AppFixture.SkipReason;
        }
    }
}
