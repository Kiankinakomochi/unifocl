using System.Globalization;
using System.Text.Json;

/// <summary>One row of <c>unity install-modules --list</c>.</summary>
internal sealed record UnityModule(string Id, string Name, bool IsInstalled);

/// <summary>
/// Lists and installs Editor modules, such as platform build support, with <c>unity install-modules</c>.
/// </summary>
internal static class UnityModuleInstaller
{
    private static readonly TimeSpan ListLimit = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan InstallLimit = TimeSpan.FromMinutes(10);

    // The Unity Hub and the Unity CLI share one install lock, and the CLI waits for it without a limit
    // by default. This comes on top of InstallLimit, so waiting doesn't use up the install's own time.
    private static readonly TimeSpan LockWaitLimit = TimeSpan.FromMinutes(2);

    // Exit codes from the table in `unity --help`.
    private const int NetworkUnreachable = 7;
    private const int InstallLocked = 9;

    /// <summary>
    /// The modules that add build support for a <c>BuildTarget</c>, best first. Unity publishes different
    /// ones per host: the IL2CPP variant exists only on the target's own platform (Linux excepted), and
    /// other hosts get Mono. So the choice is made against what <see cref="ListAsync"/> returns.
    /// </summary>
    public static IReadOnlyList<string> ModuleIdsFor(string targetToken) => targetToken.ToLowerInvariant() switch
    {
        "standalonewindows64" or "win64" => ["windows-il2cpp", "windows-mono"],
        "standaloneosx" => ["mac-il2cpp", "mac-mono"],
        "standalonelinux64" => ["linux-il2cpp", "linux-mono"],
        "android" => ["android"],
        "ios" => ["ios"],
        "webgl" => ["webgl"],
        _ => [],
    };

    /// <summary>The first of <paramref name="preferredIds"/> that the Editor offers, or <c>null</c>.</summary>
    public static UnityModule? Select(IReadOnlyList<UnityModule> available, IReadOnlyList<string> preferredIds) =>
        preferredIds
            .Select(id => available.FirstOrDefault(module => module.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
            .FirstOrDefault(module => module is not null);

    /// <summary>The modules Unity offers for an installed Editor, or an error message.</summary>
    public static async Task<(IReadOnlyList<UnityModule> Modules, string? Error)> ListAsync(
        string editorVersion,
        CancellationToken cancellationToken = default)
    {
        var unityCli = UnityCliLocator.Locate();
        if (unityCli is null)
        {
            return ([], UnityCliLocator.InstallHint);
        }

        var run = await UnityCommandTransport.RunAsync(
            unityCli,
            ["install-modules", "--list", "--editor-version", editorVersion, "--no-banner", "--non-interactive", "--format", "json"],
            ListLimit,
            cancellationToken);
        return run.TimedOut
            ? ([], $"`unity install-modules --list` did not finish within {ListLimit.TotalSeconds:0}s")
            : ParseList(run);
    }

    internal static (IReadOnlyList<UnityModule> Modules, string? Error) ParseList(UnityCommandTransport.ProcessRun run)
    {
        if (!UnityEditorLifecycle.TryParseEnvelope(run.Stdout, out var success, out var data, out _, out var message) || !success)
        {
            return ([], message ?? PipelineOutput.ParseError(run.Stderr, $"`unity install-modules --list` exited with code {run.ExitCode}"));
        }

        if (data is not { } payload || !payload.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
        {
            return ([], "`unity install-modules --list` returned no module list");
        }

        // `status` is display text in the CLI's language, so only `isInstalled` is read.
        var modules = items.EnumerateArray()
            .Select(item => new UnityModule(
                GetString(item, "id") ?? string.Empty,
                GetString(item, "name") ?? string.Empty,
                item.TryGetProperty("isInstalled", out var installed) && installed.ValueKind == JsonValueKind.True))
            .Where(module => module.Id.Length > 0)
            .ToList();
        return (modules, null);
    }

    /// <summary>Installs one module. Returns an error message, or <c>null</c> on success.</summary>
    /// <param name="onLine">Receives progress lines, one at a time, on a background thread.</param>
    public static async Task<string?> InstallAsync(
        string editorVersion,
        string moduleId,
        Action<string> onLine,
        CancellationToken cancellationToken = default)
    {
        var unityCli = UnityCliLocator.Locate();
        if (unityCli is null)
        {
            return UnityCliLocator.InstallHint;
        }

        var gate = new object();
        string? lastLine = null;
        void Report(string? line)
        {
            lock (gate)
            {
                if (!string.IsNullOrWhiteSpace(line) && line != lastLine)
                {
                    lastLine = line;
                    onLine(line);
                }
            }
        }

        var run = await UnityCommandTransport.RunAsync(
            unityCli,
            BuildInstallArguments(editorVersion, moduleId),
            InstallLimit + LockWaitLimit,
            cancellationToken,
            line => Report(FormatProgress(line)),
            Report);
        return DescribeFailure(run, editorVersion, moduleId);
    }

    /// <summary>
    /// The argv for one install. It never has <c>--accept-eula</c>: accepting a license is the user's
    /// decision, so a module that needs one fails and <see cref="DescribeFailure"/> says how to go on.
    /// </summary>
    internal static List<string> BuildInstallArguments(string editorVersion, string moduleId) =>
    [
        "install-modules",
        "--editor-version", editorVersion,
        "--module", moduleId,
        "--timeout", ((int)LockWaitLimit.TotalSeconds).ToString(CultureInfo.InvariantCulture),
        "--no-banner",
        "--non-interactive",
        "--format", "ndjson",
    ];

    internal static string? DescribeFailure(UnityCommandTransport.ProcessRun run, string editorVersion, string moduleId)
    {
        if (run.TimedOut)
        {
            return $"the install did not finish within {(InstallLimit + LockWaitLimit).TotalMinutes:0} minutes and was stopped. {RunYourself(editorVersion, moduleId)}";
        }

        if (run.ExitCode == 0)
        {
            return null;
        }

        // The last stdout line is the result frame, which has the same fields as the JSON envelope.
        var resultFrame = run.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
        UnityEditorLifecycle.TryParseEnvelope(resultFrame, out _, out _, out var code, out var message);
        var reason = message ?? PipelineOutput.ParseError(run.Stderr, "no further detail");
        if (MentionsLicense(code) || MentionsLicense(reason) || MentionsLicense(run.Stderr))
        {
            return $"module {moduleId} has a license that you must accept yourself; unifocl does not accept licenses for you. "
                + $"{RunYourself(editorVersion, moduleId)} (Unity CLI: {reason})";
        }

        return run.ExitCode switch
        {
            InstallLocked => $"another Unity install, from the Hub or the Unity CLI, is still running; try again when it is done (Unity CLI: {reason})",
            NetworkUnreachable => $"the Unity CLI could not reach Unity's download service ({reason})",
            _ => $"`unity install-modules` exited with code {run.ExitCode}: {reason}",
        };
    }

    /// <summary>
    /// One stdout line as progress text, or <c>null</c> for nothing to show. Percentages are rounded down
    /// to tens, so that repeated frames collapse into a few lines.
    /// </summary>
    internal static string? FormatProgress(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            var frame = document.RootElement;
            if (frame.ValueKind != JsonValueKind.Object || GetString(frame, "type") == "result")
            {
                return null;
            }

            var parts = new[]
            {
                GetString(frame, "name"),
                GetString(frame, "phase"),
                GetString(frame, "message") ?? GetString(frame, "msg"),
                frame.TryGetProperty("pct", out var pct) && pct.ValueKind == JsonValueKind.Number
                    ? $"{(int)(pct.GetDouble() / 10) * 10}%"
                    : null,
            };
            return string.Join(' ', parts.Where(part => !string.IsNullOrWhiteSpace(part)));
        }
        catch (JsonException)
        {
            return line;
        }
    }

    private static string RunYourself(string editorVersion, string moduleId) =>
        $"Run this in your own terminal, then retry: unity install-modules --editor-version {editorVersion} --module {moduleId}";

    private static bool MentionsLicense(string? text) =>
        text is not null
        && (text.Contains("eula", StringComparison.OrdinalIgnoreCase)
            || text.Contains("license agreement", StringComparison.OrdinalIgnoreCase)
            || text.Contains("license terms", StringComparison.OrdinalIgnoreCase));

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
