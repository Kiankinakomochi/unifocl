using System.Diagnostics;

/// <summary>
/// Turns the Editor's "requested" reply to <c>playmode-start</c> and <c>playmode-stop</c> into the outcome,
/// by polling the Editor's Play Mode state until the transition settles.
/// </summary>
/// <remarks>
/// Unity only takes note of the request when the command runs. The transition comes later, usually with a
/// domain reload that drops the Editor link, and Unity can refuse it. A poll without an answer therefore
/// means "still reloading", never "failed".
/// </remarks>
internal sealed class PlaymodeTransitionWaiter
{
    private const string StartAction = "playmode-start";
    private const string StopAction = "playmode-stop";
    private const string CompletedKind = "playmode";
    private const string DryRunKind = "dry-run";

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(100);

    // How long the Editor must stay settled in the old mode before that counts as a refusal. It covers the
    // gap between accepting the request and starting the transition.
    private static readonly TimeSpan DefaultRefusalGrace = TimeSpan.FromMilliseconds(1500);

    private readonly Func<Task<PlaymodeStateDto?>> _readState;
    private readonly TimeSpan _timeout;
    private readonly TimeSpan _pollInterval;
    private readonly TimeSpan _refusalGrace;

    /// <param name="readState">Reads the Editor's state; <c>null</c> when the Editor did not answer.</param>
    public PlaymodeTransitionWaiter(
        Func<Task<PlaymodeStateDto?>> readState,
        TimeSpan? timeout = null,
        TimeSpan? pollInterval = null,
        TimeSpan? refusalGrace = null)
    {
        _readState = readState;
        _timeout = timeout ?? DefaultTimeout;
        _pollInterval = pollInterval ?? DefaultPollInterval;
        _refusalGrace = refusalGrace ?? DefaultRefusalGrace;
    }

    /// <summary>Whether <paramref name="action"/> starts a transition that has to be waited for.</summary>
    public static bool Handles(string action) =>
        action.Equals(StartAction, StringComparison.OrdinalIgnoreCase)
        || action.Equals(StopAction, StringComparison.OrdinalIgnoreCase);

    /// <summary>The final response to <paramref name="action"/>, given the Editor's reply to the request.</summary>
    public async Task<ProjectCommandResponseDto> CompleteAsync(
        string action,
        ProjectCommandResponseDto response,
        Action<string>? onStatus = null)
    {
        if (!response.Ok || response.Kind == DryRunKind)
        {
            return response;
        }

        if (response.Kind == CompletedKind)
        {
            // The kind older Editor packages reply with. They have no state command to poll.
            return Failure(
                $"{response.Message} was requested, but its outcome is unknown: the project's unifocl Editor package "
                + "is older than this CLI and cannot report it. Run /init, let Unity recompile, and check the Editor's state");
        }

        var entering = action.Equals(StartAction, StringComparison.OrdinalIgnoreCase);
        onStatus?.Invoke(entering ? "waiting for the Editor to enter Play Mode" : "waiting for the Editor to return to Edit Mode");

        var elapsed = Stopwatch.StartNew();
        TimeSpan? settledInOldModeSince = null;
        PlaymodeStateDto? state;
        do
        {
            state = await _readState();
            if (state is null || state.Changing || state.IsCompiling && state.IsPlaying != entering)
            {
                settledInOldModeSince = null;
            }
            else if (state.IsPlaying == entering)
            {
                return new ProjectCommandResponseDto(
                    true,
                    entering ? "entered Play Mode" : "exited Play Mode",
                    CompletedKind,
                    null);
            }
            else
            {
                settledInOldModeSince ??= elapsed.Elapsed;
                if (elapsed.Elapsed - settledInOldModeSince >= _refusalGrace)
                {
                    return Failure(DescribeRefusal(entering, state));
                }
            }

            await Task.Delay(_pollInterval);
        }
        while (elapsed.Elapsed < _timeout);

        // No "Mode" in this text: the agentic classifier would report a wrong-mode error, not a timeout.
        var reason = state switch
        {
            null => "the Editor is not answering, so it may still be reloading scripts",
            { IsCompiling: true } => "the Editor is still compiling scripts",
            _ => "the Editor is still changing over"
        };
        return Failure($"timeout: the transition has not finished after {_timeout.TotalSeconds:0}s; {reason}");
    }

    private static string DescribeRefusal(bool entering, PlaymodeStateDto state)
    {
        if (!entering)
        {
            return "the Editor is still in Play Mode: Unity did not carry out the stop, or Play Mode was started again";
        }

        if (!state.CompileFailed)
        {
            return "Unity did not stay in Play Mode: the Editor is back in Edit Mode. "
                   + "A script or an Editor extension may have cancelled it; see /console dump";
        }

        var errors = state.CompileErrors is { Length: > 0 } reported
            ? string.Join("; ", reported)
            : "see /diag compile-errors";
        return $"Unity refused to enter Play Mode because scripts have compile errors: {errors}";
    }

    private static ProjectCommandResponseDto Failure(string message) => new(false, message, CompletedKind, null);
}
