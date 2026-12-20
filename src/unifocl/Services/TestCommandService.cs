using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using Spectre.Console;

/// <summary>
/// Handles test orchestration commands (test list, test run editmode/playmode).
/// EditMode runs and listing use the Editor that has the project open. Otherwise the official Unity CLI
/// starts one: <c>unity test</c> for a run, <c>unity open</c> for a listing.
/// </summary>
internal sealed class TestCommandService
{
    private static readonly JsonSerializerOptions WriteJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HierarchyDaemonClient DaemonClient = new();

    // Short: this only decides which execution path to take, and a missing daemon is the
    // common case for CI runs.
    private static readonly TimeSpan DaemonProbeTimeout = TimeSpan.FromSeconds(3);

    // Listing scans test assemblies but runs nothing, so it should never take long.
    private static readonly TimeSpan EditorListTimeout = TimeSpan.FromMinutes(2);

    // Default timeout for EditMode runs; PlayMode gets its own override.
    private static readonly TimeSpan DefaultEditModeTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan DefaultPlayModeTimeout = TimeSpan.FromMinutes(30);

    // Covers an Editor start with a cold Library, which a listing needs when none is running.
    private static readonly TimeSpan ListOpenTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ListCloseTimeout = TimeSpan.FromSeconds(30);

    // `unity test` stops the Editor itself at --timeout, which can take it more than 10 s. Only a CLI
    // that is still there after this is killed, together with the Editor it started.
    private static readonly TimeSpan UnityTestKillGrace = TimeSpan.FromSeconds(30);

    // Exit codes of `unity test`, from the table in `unity --help`.
    private const int UnityCliSuccess = 0;
    private const int UnityCliTestsFailed = 8;
    private const int UnityCliTimedOut = 14;

    private const int FailureDetailLineLimit = 12;
    private const int FailureDetailLengthLimit = 600;

    private const string FatalErrorBanner = "Aborting batchmode due to fatal error";

    private const string ProjectLockedMessage =
        "another Unity instance already has this project open (Temp/UnityLockfile is held). "
        + "Unity cannot open the same project twice, so the run would abort before any test executes. "
        + "Quit that editor and retry — note that /close releases the lock only when unifocl launched "
        + "the editor itself in host mode; in bridge mode it detaches the session and leaves your "
        + "editor running. Alternatively, point the run at a separate clone or git worktree. "
        + "EditMode tests do not need any of this when a project is open: they run inside the "
        + "attached editor.";

    public async Task HandleTestCommandAsync(
        string input,
        CliSessionState session,
        Action<string> log,
        CancellationToken cancellationToken = default)
    {
        if (session.Mode != CliMode.Project || string.IsNullOrWhiteSpace(session.CurrentProjectPath))
        {
            log("[red]error[/]: test: open a project first with /open");
            return;
        }

        var tokens = Tokenize(input);
        // Accepts both "test <sub>" and "/test <sub>"
        var head = tokens.Count > 0 ? tokens[0].TrimStart('/').ToLowerInvariant() : string.Empty;
        if (head != "test")
        {
            log("[x] usage: test <list|run editmode|run playmode>");
            return;
        }

        if (tokens.Count < 2)
        {
            log("[x] usage: test <list|run editmode|run playmode>");
            return;
        }

        var subcommand = tokens[1].ToLowerInvariant();
        switch (subcommand)
        {
            case "list":
                await HandleListAsync(session, log, cancellationToken);
                return;

            case "run":
                if (tokens.Count < 3)
                {
                    log("[x] usage: test run <editmode|playmode> [--timeout <seconds>]");
                    return;
                }

                var platform = tokens[2].ToLowerInvariant();
                if (platform != "editmode" && platform != "playmode")
                {
                    log($"[x] unsupported test platform: {Markup.Escape(tokens[2])} (use editmode or playmode)");
                    return;
                }

                // Parse --timeout flag
                var timeoutSeconds = platform == "playmode"
                    ? (int)DefaultPlayModeTimeout.TotalSeconds
                    : (int)DefaultEditModeTimeout.TotalSeconds;

                for (var i = 3; i < tokens.Count - 1; i++)
                {
                    if (tokens[i].Equals("--timeout", StringComparison.OrdinalIgnoreCase)
                        && int.TryParse(tokens[i + 1], out var parsedSecs)
                        && parsedSecs > 0)
                    {
                        timeoutSeconds = parsedSecs;
                        break;
                    }
                }

                var testPlatform = platform == "editmode" ? TestPlatform.EditMode : TestPlatform.PlayMode;
                await HandleRunAsync(session, testPlatform, TimeSpan.FromSeconds(timeoutSeconds), log, cancellationToken);
                return;

            case "flaky-report":
                await HandleFlakyReportAsync(session, log, cancellationToken);
                return;

            default:
                log($"[x] unknown test subcommand: {Markup.Escape(tokens[1])}");
                log("supported: test list | test run editmode | test run playmode | test flaky-report");
                return;
        }
    }

    // ── Public helpers for ExecV2 direct dispatch ────────────────────────────

    /// <summary>
    /// ExecV2 entry-point for test.list. Returns a list of <see cref="TestCaseEntry"/>.
    /// </summary>
    public async Task<(bool Ok, object? Result, string? Error)> ExecListAsync(
        string projectPath,
        CancellationToken cancellationToken = default)
    {
        if (await TryResolveLiveDaemonPortAsync(projectPath).ConfigureAwait(false) is int livePort)
        {
            var (editorEntries, editorError) = await ListInEditorAsync(
                projectPath, livePort, EditorListTimeout, null, cancellationToken).ConfigureAwait(false);
            return editorError is not null ? (false, null, editorError) : (true, editorEntries, null);
        }

        var editorPath = ResolveEditorPath(projectPath, out var resolveError);
        if (editorPath is null)
        {
            return (false, null, resolveError);
        }

        if (IsProjectLockHeld(projectPath))
        {
            return (false, null, ProjectLockedMessage);
        }

        var (entries, error) = await ListTestsAsync(projectPath, editorPath, null, cancellationToken)
            .ConfigureAwait(false);
        if (error is not null)
        {
            return (false, null, error);
        }

        return (true, entries, null);
    }

    /// <summary>
    /// ExecV2 entry-point for test.run. Returns a <see cref="TestRunResult"/>.
    /// </summary>
    public async Task<(bool Ok, object? Result, string? Error)> ExecRunAsync(
        string projectPath,
        TestPlatform platform,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (platform == TestPlatform.EditMode
            && await TryResolveLiveDaemonPortAsync(projectPath).ConfigureAwait(false) is int livePort)
        {
            var editorOutcome = await RunInEditorAsync(
                projectPath, livePort, timeout, null, cancellationToken).ConfigureAwait(false);
            return editorOutcome.Error is not null
                ? (false, null, editorOutcome.Error)
                : (editorOutcome.Ok, editorOutcome.Result, null);
        }

        var editorPath = ResolveEditorPath(projectPath, out var resolveError);
        if (editorPath is null)
        {
            return (false, null, resolveError);
        }

        if (IsProjectLockHeld(projectPath))
        {
            return (false, null, ProjectLockedMessage);
        }

        var outcome = await RunTestsAsync(projectPath, editorPath, platform, timeout, cancellationToken)
            .ConfigureAwait(false);
        if (outcome.Error is not null)
        {
            return (false, null, outcome.Error);
        }

        return (outcome.Ok, outcome.Result, null);
    }

    /// <summary>
    /// ExecV2 entry-point for test.flaky-report. Returns a <see cref="FlakyReportResult"/>.
    /// </summary>
    public (bool Ok, object? Result, string? Error) ExecFlakyReportAsync(string projectPath)
    {
        var store = new TestHistoryStore(projectPath);
        var history = store.ReadAll();
        if (history.Count == 0)
        {
            return (false, null, "no test history found — run tests at least once to build history");
        }

        var result = ComputeFlakyReport(history);
        return (true, result, null);
    }

    // ── Private handlers ─────────────────────────────────────────────────────

    private async Task HandleListAsync(
        CliSessionState session,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var projectPath = session.CurrentProjectPath!;

        List<TestCaseEntry> entries;
        string? error;

        if (await TryResolveLiveDaemonPortAsync(projectPath) is int livePort)
        {
            log("[grey]test[/]: listing tests in the attached editor (EditMode)...");
            (entries, error) = await ListInEditorAsync(
                projectPath, livePort, EditorListTimeout, log, cancellationToken);
        }
        else
        {
            log("[grey]test[/]: resolving Unity editor...");

            var editorPath = ResolveEditorPath(projectPath, out var resolveError);
            if (editorPath is null)
            {
                log($"[red]error[/]: test: {Markup.Escape(resolveError ?? "could not resolve Unity editor")}");
                return;
            }

            log($"[grey]test[/]: editor: {Markup.Escape(editorPath)}");

            if (IsProjectLockHeld(projectPath))
            {
                log($"[red]error[/]: test: {Markup.Escape(ProjectLockedMessage)}");
                return;
            }

            log("[grey]test[/]: starting the editor in batchmode to list tests (EditMode)...");
            (entries, error) = await ListTestsAsync(projectPath, editorPath, log, cancellationToken);
        }

        if (error is not null)
        {
            log($"[red]error[/]: test: {Markup.Escape(error)}");
            return;
        }

        log($"[green]test[/]: found {entries.Count} test(s)");
        foreach (var entry in entries)
        {
            log($"  [white]{Markup.Escape(entry.TestName)}[/] [grey]({Markup.Escape(entry.Assembly)})[/]");
        }
    }

    private async Task HandleRunAsync(
        CliSessionState session,
        TestPlatform platform,
        TimeSpan timeout,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        var projectPath = session.CurrentProjectPath!;
        var platformLabel = platform == TestPlatform.EditMode ? "EditMode" : "PlayMode";

        TestRunOutcome outcome;

        if (platform == TestPlatform.EditMode
            && await TryResolveLiveDaemonPortAsync(projectPath) is int livePort)
        {
            log($"[grey]test[/]: running EditMode tests in the attached editor (timeout: {(int)timeout.TotalSeconds}s)...");
            outcome = await RunInEditorAsync(projectPath, livePort, timeout, log, cancellationToken);
        }
        else
        {
            log($"[grey]test[/]: resolving Unity editor...");

            var editorPath = ResolveEditorPath(projectPath, out var resolveError);
            if (editorPath is null)
            {
                log($"[red]error[/]: test: {Markup.Escape(resolveError ?? "could not resolve Unity editor")}");
                return;
            }

            log($"[grey]test[/]: editor: {Markup.Escape(editorPath)}");

            if (IsProjectLockHeld(projectPath))
            {
                log($"[red]error[/]: test: {Markup.Escape(ProjectLockedMessage)}");
                return;
            }

            log($"[grey]test[/]: running {Markup.Escape(platformLabel)} tests (timeout: {(int)timeout.TotalSeconds}s)...");
            outcome = await RunTestsAsync(projectPath, editorPath, platform, timeout, cancellationToken);
        }

        if (outcome.Error is not null)
        {
            log($"[red]error[/]: test: {Markup.Escape(outcome.Error)}");
            return;
        }

        var result = outcome.Result;
        log(FormatRunSummary(platformLabel, result));
        log($"[grey]test[/]: artifacts: {Markup.Escape(result.ArtifactsPath)}");

        if (result.Failed > 0)
        {
            foreach (var failure in result.Failures)
            {
                log($"  [red]FAIL[/] {Markup.Escape(failure.TestName)}");
                if (!string.IsNullOrWhiteSpace(failure.Message))
                {
                    log($"       {Markup.Escape(failure.Message)}");
                }
            }
        }
    }

    /// <summary>
    /// Formats the run totals. The leading style is load-bearing: the agentic issue classifier skips
    /// [green] lines and keys on a leading "error", and that decides the exec exit code.
    /// </summary>
    internal static string FormatRunSummary(string platformLabel, TestRunResult result)
    {
        var label = result.Failed == 0 ? "[green]test[/]" : "[red]error[/]: test";
        return $"{label}: {platformLabel} — total={result.Total} passed={result.Passed} failed={result.Failed} skipped={result.Skipped} ({result.DurationMs:0}ms)";
    }

    // ── Flaky report ─────────────────────────────────────────────────────────

    private static async Task HandleFlakyReportAsync(
        CliSessionState session,
        Action<string> log,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var projectPath = session.CurrentProjectPath!;
        var store = new TestHistoryStore(projectPath);
        var history = store.ReadAll();

        if (history.Count == 0)
        {
            log("[yellow]test[/]: no test history found — run tests at least once to build history");
            return;
        }

        var report = ComputeFlakyReport(history);
        log($"[grey]test[/]: analysed [white]{report.RunsAnalyzed}[/] run(s), [white]{report.TotalTests}[/] unique test(s)");

        if (report.FlakyTests.Count == 0)
        {
            log("[green]test[/]: no flaky tests detected");
            return;
        }

        log($"[yellow]test[/]: [white]{report.FlakyTests.Count}[/] flaky test(s) found:");
        foreach (var ft in report.FlakyTests)
        {
            var scoreBar = $"{ft.FlakyScore:0.00}";
            log($"  [red]~[/] {Markup.Escape(ft.TestName)}");
            log($"    pass={ft.PassCount} fail={ft.FailCount} runs={ft.TotalRuns} score={scoreBar}");
        }
    }

    private static FlakyReportResult ComputeFlakyReport(List<TestHistoryRecord> history)
    {
        // Aggregate per-test outcome across all runs.
        var passCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var failCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var run in history)
        {
            foreach (var entry in run.Results)
            {
                if (!passCounts.ContainsKey(entry.TestName)) passCounts[entry.TestName] = 0;
                if (!failCounts.ContainsKey(entry.TestName)) failCounts[entry.TestName] = 0;

                switch (entry.Outcome)
                {
                    case TestOutcome.Passed:
                        passCounts[entry.TestName]++;
                        break;
                    case TestOutcome.Failed:
                        failCounts[entry.TestName]++;
                        break;
                }
            }
        }

        var allTests = passCounts.Keys.Union(failCounts.Keys).ToList();
        var flaky = new List<FlakyTestResult>();

        foreach (var test in allTests)
        {
            passCounts.TryGetValue(test, out var p);
            failCounts.TryGetValue(test, out var f);
            if (p == 0 || f == 0) continue; // not flaky

            var total = p + f;
            var score = (double)Math.Min(p, f) / total;
            flaky.Add(new FlakyTestResult(test, p, f, total, Math.Round(score, 4)));
        }

        flaky.Sort((a, b) => b.FlakyScore.CompareTo(a.FlakyScore));

        return new FlakyReportResult(history.Count, allTests.Count, flaky);
    }

    private static void AppendToHistory(
        string projectPath,
        TestPlatform platform,
        TestRunResult result,
        string resultsFile)
    {
        try
        {
            var store = new TestHistoryStore(projectPath);
            var entries = ParseAllTestOutcomes(resultsFile);
            var record = new TestHistoryRecord(
                RunId: Guid.NewGuid().ToString("N"),
                TimestampUtc: DateTime.UtcNow.ToString("O"),
                Platform: platform.ToString(),
                Total: result.Total,
                Passed: result.Passed,
                Failed: result.Failed,
                Skipped: result.Skipped,
                DurationMs: result.DurationMs,
                Results: entries);
            store.Append(record);
        }
        catch
        {
            // History capture is best-effort — never fail a test run due to store errors.
        }
    }

    /// <summary>
    /// Parses all test-case outcomes from NUnit v3 XML (not just failures).
    /// Required so that flaky detection can observe Pass→Fail and Fail→Pass transitions.
    /// </summary>
    private static List<TestResultEntry> ParseAllTestOutcomes(string resultsFile)
    {
        var entries = new List<TestResultEntry>();
        if (!File.Exists(resultsFile))
        {
            return entries;
        }

        try
        {
            var doc = XDocument.Load(resultsFile);
            foreach (var testCase in doc.Root?.Descendants("test-case") ?? Enumerable.Empty<XElement>())
            {
                var testName = testCase.Attribute("fullname")?.Value
                    ?? testCase.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(testName))
                {
                    continue;
                }

                var resultAttr = testCase.Attribute("result")?.Value ?? string.Empty;
                var outcome = resultAttr.Equals("Passed", StringComparison.OrdinalIgnoreCase) ? TestOutcome.Passed
                    : resultAttr.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? TestOutcome.Failed
                    : TestOutcome.Skipped;

                var durationMs = ParseDoubleAttr(testCase, "duration") * 1000.0;
                entries.Add(new TestResultEntry(testName, outcome, durationMs));
            }
        }
        catch
        {
            // best-effort
        }

        return entries;
    }

    // ── In-editor execution (attached daemon) ────────────────────────────────

    /// <summary>
    /// Resolves the project's daemon port when a live editor bridge is answering on it.
    /// Its presence is what makes in-editor execution possible — and, equally, what makes the
    /// `unity test` impossible, since that editor holds the project lock.
    /// </summary>
    private static async Task<int?> TryResolveLiveDaemonPortAsync(string projectPath)
    {
        try
        {
            var port = DaemonControlService.ResolveProjectDaemonPort(projectPath);
            return await DaemonControlService
                .IsProjectCommandEndpointResponsiveAsync(port, DaemonProbeTimeout)
                .ConfigureAwait(false)
                ? port
                : null;
        }
        catch
        {
            // An unreachable daemon just means the Unity CLI has to start an Editor.
            return null;
        }
    }

    /// <summary>
    /// Runs EditMode tests inside the attached editor. The editor writes NUnit XML in the same
    /// format and location that <c>unity test</c> runs use, so results parse identically.
    /// </summary>
    private static async Task<TestRunOutcome> RunInEditorAsync(
        string projectPath,
        int port,
        TimeSpan timeout,
        Action<string>? log,
        CancellationToken cancellationToken)
    {
        var artifactsDir = GetArtifactsDir(projectPath);
        var empty = new TestRunResult(0, 0, 0, 0, 0, artifactsDir, []);

        var (accepted, dispatchError) = await DispatchTestJobAsync(
            port, "test-run", cancellationToken).ConfigureAwait(false);
        if (dispatchError is not null)
        {
            return new TestRunOutcome(false, empty, dispatchError);
        }

        var stopwatch = Stopwatch.StartNew();
        var wait = await new TestCompletionWaiter()
            .WaitAsync(
                projectPath,
                accepted!.RequestId,
                timeout,
                elapsed => log?.Invoke($"[grey]test[/]: still running... {elapsed.TotalSeconds:0}s elapsed"),
                cancellationToken)
            .ConfigureAwait(false);
        stopwatch.Stop();

        if (wait.Outcome != TestCompletionWaiter.WaitOutcome.Completed || wait.Payload is null)
        {
            return new TestRunOutcome(false, empty, wait.Diagnostic ?? "the editor did not report test completion");
        }

        if (!wait.Payload.Ok)
        {
            return new TestRunOutcome(false, empty, DescribeEditorFailure(wait.Payload));
        }

        // Recomputed rather than taken from the payload, the same way TestCompletionWaiter
        // recomputes the marker path: the editor writes into the artifacts directory it shares
        // with `unity test` runs, so there is nothing to learn from the reported value.
        var resultsFile = Path.Combine(artifactsDir, "test-results-editmode.xml");

        if (!File.Exists(resultsFile))
        {
            return new TestRunOutcome(false, empty,
                $"the editor reported completion but wrote no results file at {resultsFile}");
        }

        var result = ParseNUnitResults(resultsFile, stopwatch.Elapsed.TotalMilliseconds, artifactsDir);
        AppendToHistory(projectPath, TestPlatform.EditMode, result, resultsFile);
        return new TestRunOutcome(result.Failed == 0, result, null);
    }

    /// <summary>
    /// Lists EditMode tests through the attached editor. Names come from the test tree rather
    /// than scraped stdout, so assemblies are exact and Unity log noise cannot leak in.
    /// </summary>
    private static async Task<(List<TestCaseEntry> Entries, string? Error)> ListInEditorAsync(
        string projectPath,
        int port,
        TimeSpan timeout,
        Action<string>? log,
        CancellationToken cancellationToken)
    {
        var (accepted, dispatchError) = await DispatchTestJobAsync(
            port, "test-list", cancellationToken).ConfigureAwait(false);
        if (dispatchError is not null)
        {
            return ([], dispatchError);
        }

        var wait = await new TestCompletionWaiter()
            .WaitAsync(
                projectPath,
                accepted!.RequestId,
                timeout,
                elapsed => log?.Invoke($"[grey]test[/]: still listing... {elapsed.TotalSeconds:0}s elapsed"),
                cancellationToken)
            .ConfigureAwait(false);

        if (wait.Outcome != TestCompletionWaiter.WaitOutcome.Completed || wait.Payload is null)
        {
            return ([], wait.Diagnostic ?? "the editor did not report the test list");
        }

        if (!wait.Payload.Ok)
        {
            return ([], DescribeEditorFailure(wait.Payload));
        }

        var entries = (wait.Payload.Tests ?? [])
            .Select(test => new TestCaseEntry(test.TestName ?? string.Empty, test.Assembly ?? "Unknown"))
            .Where(entry => !string.IsNullOrWhiteSpace(entry.TestName))
            .ToList();
        return (entries, null);
    }

    private static async Task<(TestJobAcceptedDto? Accepted, string? Error)> DispatchTestJobAsync(
        int port,
        string action,
        CancellationToken cancellationToken)
    {
        var requestId = $"{action.Replace("-", string.Empty)}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid().ToString("N")[..8]}";
        var dto = MutationIntentFactory.EnsureProjectIntent(
            new ProjectCommandRequestDto(action, null, null, null, requestId));

        ProjectCommandResponseDto response;
        try
        {
            response = await DaemonClient.ExecuteProjectCommandAsync(port, dto).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return (null, $"could not reach the Editor through the Unity CLI: {ex.Message}");
        }

        // Reported rather than thrown: callers of this method promise ExecV2 a structured
        // (Ok, Result, Error) and an escaping OperationCanceledException would break that.
        if (cancellationToken.IsCancellationRequested)
        {
            return (null, "cancelled before the editor reported acceptance");
        }

        if (!response.Ok)
        {
            return (null, response.Message);
        }

        var accepted = TryParseAccepted(response.Content);
        if (accepted is null || string.IsNullOrWhiteSpace(accepted.RequestId))
        {
            return (null, "the editor accepted the request but returned no tracking id");
        }

        return (accepted, null);
    }

    /// <summary>
    /// Guarantees a non-empty error string. An empty message would leave <c>Error</c> null on a
    /// failed outcome, and the caller would fall through and print a green zero-count summary —
    /// the exact failure mode the surrounding work exists to remove.
    /// </summary>
    private static string DescribeEditorFailure(TestJobResultDto payload) =>
        string.IsNullOrWhiteSpace(payload.Message)
            ? "the editor reported a failure with no message"
            : payload.Message;

    private static TestJobAcceptedDto? TryParseAccepted(string? content)
    {
        try
        {
            return string.IsNullOrWhiteSpace(content)
                ? null
                : JsonSerializer.Deserialize<TestJobAcceptedDto>(content, WebJsonOptions);
        }
        catch
        {
            return null;
        }
    }

    // ── Execution core ────────────────────────────────────────────────────────

    private sealed record TestRunOutcome(bool Ok, TestRunResult Result, string? Error);

    /// <summary>
    /// Shared run path for the CLI and ExecV2 entry points. A missing results file is reported as
    /// a real error rather than a zero-count success, so a Unity that never started is
    /// distinguishable from a project that genuinely has no tests.
    /// </summary>
    private static async Task<TestRunOutcome> RunTestsAsync(
        string projectPath,
        string editorPath,
        TestPlatform platform,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var artifactsDir = GetArtifactsDir(projectPath);
        Directory.CreateDirectory(artifactsDir);

        var platformFlag = platform == TestPlatform.EditMode ? "EditMode" : "PlayMode";
        var resultsFile = Path.Combine(artifactsDir,
            platform == TestPlatform.EditMode ? "test-results-editmode.xml" : "test-results-playmode.xml");
        var logFile = Path.Combine(artifactsDir,
            platform == TestPlatform.EditMode ? "unity-editmode.log" : "unity-playmode.log");

        var empty = new TestRunResult(0, 0, 0, 0, 0, artifactsDir, []);
        var unityCli = UnityCliLocator.Locate();
        if (unityCli is null)
        {
            return new TestRunOutcome(false, empty, UnityCliLocator.InstallHint);
        }

        // Drop the previous run's XML first: if Unity fails to start, a leftover file would
        // otherwise be parsed and reported as this run's result.
        TryDeleteFile(resultsFile);

        // Guards the case where the stale file could not be deleted: only a file written after this
        // point belongs to the run we are about to start.
        var runStartedUtc = DateTime.UtcNow.AddSeconds(-2);

        var stopwatch = Stopwatch.StartNew();
        UnityCommandTransport.ProcessRun run;
        using (var editorLog = new EditorLogFile(logFile))
        {
            try
            {
                run = await UnityCommandTransport.RunAsync(
                    unityCli,
                    BuildTestRunArguments(projectPath, editorPath, platform, resultsFile, timeout),
                    timeout + UnityTestKillGrace,
                    cancellationToken,
                    onStdoutLine: null,
                    onStderrLine: editorLog.WriteLine).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Reported rather than thrown: callers promise ExecV2 a structured (Ok, Result, Error).
                return new TestRunOutcome(false, empty, $"the run was cancelled and Unity was stopped; output so far: {logFile}");
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
            {
                return new TestRunOutcome(false, empty, $"could not start the Unity CLI at {unityCli}: {ex.Message}");
            }
        }

        stopwatch.Stop();

        var result = ProducedResults(resultsFile, runStartedUtc)
            ? ParseNUnitResults(resultsFile, stopwatch.Elapsed.TotalMilliseconds, artifactsDir)
            : null;
        if (!IsCompletedRun(run, result))
        {
            return new TestRunOutcome(
                false,
                empty with { DurationMs = stopwatch.Elapsed.TotalMilliseconds },
                BuildFailureMessage(run, result, logFile));
        }

        AppendToHistory(projectPath, platform, result, resultsFile);
        return new TestRunOutcome(result.Failed == 0, result, null);
    }

    /// <summary>The argv for one <c>unity test</c> run. Everything after <c>--</c> goes to the Editor.</summary>
    internal static List<string> BuildTestRunArguments(
        string projectPath,
        string editorPath,
        TestPlatform platform,
        string resultsFile,
        TimeSpan timeout) =>
    [
        "test", Path.GetFullPath(projectPath),
        "--mode", platform == TestPlatform.EditMode ? "EditMode" : "PlayMode",
        "--output", resultsFile,
        "--timeout", Math.Max(1, (int)Math.Ceiling(timeout.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture),
        "--editor-path", UnityEditorPathService.ToUnityCliEditorPath(editorPath),
        "--no-banner",
        "--non-interactive",
        "--format", "json",
        "--", "-nographics",
    ];

    /// <summary>
    /// Whether the run has a verdict to report. <c>unity test</c> exits 0 when all tests passed and 8 when
    /// some failed. After anything else, such as a timeout, a results file can cover only part of the
    /// suite, so it must not pass as a result. Neither must exit 8 with results that show no failure.
    /// </summary>
    internal static bool IsCompletedRun(
        UnityCommandTransport.ProcessRun run,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] TestRunResult? result) =>
        result is not null
        && !run.TimedOut
        && (run.ExitCode == UnityCliSuccess || (run.ExitCode == UnityCliTestsFailed && result.Failed > 0));

    /// <summary>
    /// Shared list path for the CLI and ExecV2 entry points when no Editor has the project open.
    /// </summary>
    /// <remarks>
    /// Neither <c>unity test</c> nor the Test Framework's command line can list tests without running
    /// them (the framework has no <c>-listTests</c>). So the Unity CLI opens a batchmode Editor, the
    /// in-editor listing runs there, and the Editor is closed again to release the project lock.
    /// </remarks>
    private static async Task<(List<TestCaseEntry> Entries, string? Error)> ListTestsAsync(
        string projectPath,
        string editorPath,
        Action<string>? log,
        CancellationToken cancellationToken)
    {
        var artifactsDir = GetArtifactsDir(projectPath);
        Directory.CreateDirectory(artifactsDir);
        var logFile = Path.Combine(artifactsDir, "unity-list.log");
        var startedAtUtc = DateTime.UtcNow;

        // The caller checked the lock, so an Editor that shows up from here on is the one opened below,
        // unless `unity open` says that it found one.
        var ownsEditor = true;
        try
        {
            log ??= _ => { };
            var open = await UnityEditorLifecycle.OpenAsync(
                projectPath,
                ignoreCompileErrors: false,
                ListOpenTimeout,
                cancellationToken,
                editorPath).ConfigureAwait(false);
            ownsEditor = !open.AlreadyOpen;
            if (!open.Ok)
            {
                return ([], DescribeOpenFailure(open));
            }

            if (!await DaemonControlService.WaitForEditorLinkAsync(projectPath, EditorListTimeout, log).ConfigureAwait(false))
            {
                var compileErrors = UnityEditorLifecycle.ReadCompileErrors(projectPath, startedAtUtc);
                return ([], compileErrors.Count > 0
                    ? $"the editor cannot list tests because scripts do not compile: {Summarize(compileErrors)}"
                    : $"the editor started but does not answer unifocl's commands. {DaemonControlService.PipelineSetupHint}");
            }

            var (entries, error) = await ListInEditorAsync(
                projectPath,
                DaemonControlService.ResolveProjectDaemonPort(projectPath),
                EditorListTimeout,
                log,
                cancellationToken).ConfigureAwait(false);
            if (error is null)
            {
                TryWriteTestList(Path.Combine(artifactsDir, "test-list.txt"), entries);
            }

            return (entries, error);
        }
        catch (OperationCanceledException)
        {
            return ([], "cancelled before the editor listed the tests");
        }
        finally
        {
            if (ownsEditor)
            {
                await CloseListingEditorAsync(projectPath, log).ConfigureAwait(false);
            }

            TryCopyFile(UnityEditorLifecycle.EditorLogPath(projectPath), logFile, startedAtUtc);
        }
    }

    internal static string DescribeOpenFailure(EditorOpenResult open)
    {
        var reason = string.IsNullOrWhiteSpace(open.Error) ? "unity open failed" : open.Error;
        return open.CompileErrors.Count > 0 ? $"{reason}: {Summarize(open.CompileErrors)}" : reason;
    }

    /// <summary>
    /// Closes the batchmode Editor opened for a listing. Runs after a cancelled or failed open too, where
    /// the Editor may have outlived the <c>unity open</c> that started it. A GUI Editor is never closed.
    /// </summary>
    private static async Task CloseListingEditorAsync(string projectPath, Action<string>? log)
    {
        string? problem;
        try
        {
            if (await UnityEditorLifecycle.FindAsync(projectPath).ConfigureAwait(false) is not { Batchmode: true })
            {
                return;
            }

            var close = await UnityEditorLifecycle.CloseAsync(projectPath, ListCloseTimeout).ConfigureAwait(false);
            problem = close.Ok ? null : close.Error ?? "unknown error";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            problem = ex.Message;
        }

        if (problem is not null)
        {
            log?.Invoke($"[yellow]test[/]: the batchmode editor opened for the listing is still running ({Markup.Escape(problem)}); "
                + $"it quits by itself after {UnityEditorLifecycle.IdleTimeoutSeconds}s without a command");
        }
    }

    private static void TryWriteTestList(string path, IEnumerable<TestCaseEntry> entries)
    {
        try
        {
            File.WriteAllLines(path, entries.Select(entry => entry.TestName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The artifact is a convenience copy; the caller already has the entries.
        }
    }

    private static void TryCopyFile(string source, string destination, DateTime writtenSinceUtc)
    {
        try
        {
            if (File.Exists(source) && File.GetLastWriteTimeUtc(source) >= writtenSinceUtc)
            {
                File.Copy(source, destination, overwrite: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Log capture is best-effort — never fail a listing because the log could not be copied.
        }
    }

    // ── Unity project lock ────────────────────────────────────────────────────

    /// <summary>
    /// Reports whether another Unity instance currently holds this project's lock. Unity refuses to
    /// open a project twice, so a held lock aborts any test run before it starts.
    /// </summary>
    /// <remarks>
    /// The lock file is probed for an exclusive open rather than merely tested for existence: a
    /// crashed editor leaves <c>Temp/UnityLockfile</c> behind, and a leftover file must not block a
    /// run that would otherwise succeed. If the probe cannot decide, the run proceeds and
    /// <see cref="BuildFailureMessage"/> recognises Unity's own multi-instance error as a backstop.
    /// </remarks>
    internal static bool IsProjectLockHeld(string projectPath)
    {
        var lockFile = Path.Combine(projectPath, "Temp", "UnityLockfile");
        if (!File.Exists(lockFile))
        {
            return false;
        }

        try
        {
            using (File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
            }

            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            // A permissions problem says nothing about the lock — let Unity make the call.
            return false;
        }
    }

    private static bool MentionsProjectLock(string stdout, string stderr)
    {
        var combined = stdout + stderr;
        return combined.Contains("already open in a running Editor", StringComparison.OrdinalIgnoreCase)
               || combined.Contains("Multiple Unity instances cannot open the same project", StringComparison.OrdinalIgnoreCase)
               || combined.Contains("another Unity instance is running with this project open", StringComparison.OrdinalIgnoreCase);
    }

    // ── Diagnostics ───────────────────────────────────────────────────────────

    /// <summary>
    /// Turns a run without a verdict into an actionable message. <c>unity test</c> streams the Editor log
    /// to stderr and reports its own error in the JSON document on stdout.
    /// </summary>
    /// <param name="result">What the run wrote before it ended, if anything. Only its counts are mentioned.</param>
    internal static string BuildFailureMessage(UnityCommandTransport.ProcessRun run, TestRunResult? result, string logFile)
    {
        UnityEditorLifecycle.TryParseEnvelope(run.Stdout, out _, out _, out _, out var cliError);
        if (MentionsProjectLock(run.Stdout, run.Stderr))
        {
            return ProjectLockedMessage;
        }

        var partialResults = result is { Total: > 0 }
            ? $" (incomplete results: total={result.Total} passed={result.Passed} failed={result.Failed} skipped={result.Skipped})"
            : string.Empty;
        if (run.TimedOut || run.ExitCode == UnityCliTimedOut)
        {
            return WithDetail($"Unity was killed after exceeding the timeout{partialResults}", ExtractFailureDetail(string.Empty, run.Stderr), logFile);
        }

        var reason = (run.ExitCode, result) switch
        {
            (UnityCliTestsFailed, not null) =>
                $"`unity test` exited with code {run.ExitCode}, which means that tests failed, but the results show no failure "
                + $"(total={result.Total} passed={result.Passed} failed={result.Failed} skipped={result.Skipped})",
            (UnityCliSuccess or UnityCliTestsFailed, _) =>
                $"`unity test` exited with code {run.ExitCode} but left no readable test results",
            (_, { Total: > 0 }) => $"`unity test` exited with code {run.ExitCode} before the run was complete{partialResults}",
            _ => $"`unity test` exited with code {run.ExitCode} without producing test output",
        };
        if (!string.IsNullOrWhiteSpace(cliError))
        {
            reason = $"{reason} ({cliError.Trim()})";
        }

        var compileErrors = UnityEditorLifecycle.ExtractCompileErrors(run.Stderr.Split('\n'));
        var detail = compileErrors.Count > 0 ? Summarize(compileErrors) : ExtractFailureDetail(string.Empty, run.Stderr);
        return WithDetail(reason, detail, logFile);
    }

    private static string WithDetail(string reason, string detail, string logFile) =>
        string.IsNullOrWhiteSpace(detail)
            ? $"{reason}; full output: {logFile}"
            : $"{reason}: {detail} (full output: {logFile})";

    /// <summary>
    /// Picks the most useful lines out of a failed run's output.
    /// </summary>
    /// <remarks>
    /// Unity writes its fatal batchmode banner to stdout while emitting licensing and native noise
    /// on stderr, so the banner is searched for across both streams before falling back to a tail.
    /// Returning the first non-empty stream's tail would surface the noise and drop the cause.
    /// </remarks>
    internal static string ExtractFailureDetail(string stdout, string stderr)
    {
        var sources = new[] { stderr, stdout }
            .Select(SplitIntoLines)
            .Where(lines => lines.Count > 0)
            .ToList();
        if (sources.Count == 0)
        {
            return string.Empty;
        }

        foreach (var lines in sources)
        {
            var bannerIndex = lines.FindIndex(line =>
                line.StartsWith(FatalErrorBanner, StringComparison.OrdinalIgnoreCase));
            if (bannerIndex >= 0)
            {
                return Summarize(lines.Skip(bannerIndex));
            }
        }

        return Summarize(sources[0].TakeLast(FailureDetailLineLimit));
    }

    private static List<string> SplitIntoLines(string? source) =>
        string.IsNullOrWhiteSpace(source)
            ? []
            : source
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToList();

    private static string Summarize(IEnumerable<string> lines)
    {
        var joined = string.Join(" | ", lines.Take(FailureDetailLineLimit));
        return joined.Length > FailureDetailLengthLimit
            ? joined[..FailureDetailLengthLimit] + "..."
            : joined;
    }

    /// <summary>
    /// Writes the Editor log as it arrives, so it can be followed during a run and survives a cancelled
    /// one. Best-effort: a run never fails because its log could not be written.
    /// </summary>
    private sealed class EditorLogFile : IDisposable
    {
        private readonly object _gate = new();
        private StreamWriter? _writer;

        public EditorLogFile(string path)
        {
            try
            {
                _writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                {
                    AutoFlush = true,
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _writer = null;
            }
        }

        public void WriteLine(string line)
        {
            lock (_gate)
            {
                try
                {
                    _writer?.WriteLine(line);
                }
                catch (IOException)
                {
                    _writer = null;
                }
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                try
                {
                    _writer?.Dispose();
                }
                catch (IOException)
                {
                    // Nothing is left to flush that could still be written.
                }

                _writer = null;
            }
        }
    }

    /// <summary>
    /// Reports whether the results file was written by the run that started at
    /// <paramref name="runStartedUtc"/>, rather than left over from an earlier one.
    /// </summary>
    internal static bool ProducedResults(string resultsFile, DateTime runStartedUtc)
    {
        try
        {
            return File.Exists(resultsFile) && File.GetLastWriteTimeUtc(resultsFile) >= runStartedUtc;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Deletion is best-effort — ProducedResults still rejects a surviving stale file.
        }
    }

    // ── Paths ────────────────────────────────────────────────────

    private static string? ResolveEditorPath(string projectPath, out string? error)
    {
        error = null;
        if (UnityEditorPathService.TryResolveEditorForProject(projectPath, out var editorPath, out _, out var resolveError))
        {
            return editorPath;
        }

        error = resolveError ?? "could not resolve Unity editor path";
        return null;
    }

    private static string GetArtifactsDir(string projectPath)
        => Path.Combine(projectPath, "Logs", "unifocl-test");

    // ── Output parsers ────────────────────────────────────────────────────────

    /// <summary>
    /// Parse NUnit v3 XML results file produced by Unity's test runner.
    /// If the file does not exist (e.g. Unity crashed), returns a zero result.
    /// </summary>
    private static TestRunResult ParseNUnitResults(string resultsFile, double durationMs, string artifactsDir)
    {
        var failures = new List<TestFailureEntry>();

        if (!File.Exists(resultsFile))
        {
            return new TestRunResult(0, 0, 0, 0, durationMs, artifactsDir, failures);
        }

        try
        {
            var doc = XDocument.Load(resultsFile);
            var testRun = doc.Root;
            if (testRun is null)
            {
                return new TestRunResult(0, 0, 0, 0, durationMs, artifactsDir, failures);
            }

            var total = ParseIntAttr(testRun, "total");
            var passed = ParseIntAttr(testRun, "passed");
            var failed = ParseIntAttr(testRun, "failed");
            var skipped = ParseIntAttr(testRun, "skipped");
            var xmlDuration = ParseDoubleAttr(testRun, "duration");
            var actualDurationMs = xmlDuration > 0 ? xmlDuration * 1000.0 : durationMs;

            // Collect failing test cases
            foreach (var testCase in testRun.Descendants("test-case"))
            {
                var result = testCase.Attribute("result")?.Value ?? string.Empty;
                if (!result.Equals("Failed", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var testName = testCase.Attribute("fullname")?.Value
                    ?? testCase.Attribute("name")?.Value
                    ?? "Unknown";
                var caseDurationMs = ParseDoubleAttr(testCase, "duration") * 1000.0;

                var failureEl = testCase.Element("failure");
                var message = failureEl?.Element("message")?.Value?.Trim() ?? string.Empty;
                var stackTrace = failureEl?.Element("stack-trace")?.Value?.Trim() ?? string.Empty;

                failures.Add(new TestFailureEntry(testName, message, stackTrace, caseDurationMs));
            }

            return new TestRunResult(total, passed, failed, skipped, actualDurationMs, artifactsDir, failures);
        }
        catch
        {
            return new TestRunResult(0, 0, 0, 0, durationMs, artifactsDir, failures);
        }
    }

    private static int ParseIntAttr(XElement el, string name)
        => int.TryParse(el.Attribute(name)?.Value, out var v) ? v : 0;

    private static double ParseDoubleAttr(XElement el, string name)
        => double.TryParse(el.Attribute(name)?.Value,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out var v) ? v : 0.0;

    // ── Tokenizer ─────────────────────────────────────────────────────────────

    private static List<string> Tokenize(string input)
    {
        var tokens = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        foreach (var ch in input)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && char.IsWhiteSpace(ch))
            {
                if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }

                continue;
            }

            current.Append(ch);
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }
}
