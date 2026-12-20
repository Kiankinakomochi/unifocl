using System.Collections.Concurrent;

/// <summary>
/// Runs Pipeline commands, and waits while the project's Editor reloads scripts instead of failing.
/// </summary>
/// <remarks>
/// A command is sent again only when it cannot run twice: it was not delivered, or the caller says that
/// resending it is safe. With no Editor, or a dead one, the first failure is returned at once.
/// </remarks>
internal sealed class EditorReloadRetry
{
    /// <summary>How long one reload may keep requests waiting.</summary>
    public static readonly TimeSpan DefaultBudget = TimeSpan.FromSeconds(120);

    // How long a running server may go without listing the command before it counts as not installed.
    private static readonly TimeSpan DefaultNotListedBudget = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(250);

    // A project's outage ends when a call gets through. One not seen for this long has ended unobserved.
    private static readonly TimeSpan OutageMemory = TimeSpan.FromSeconds(30);

    /// <summary>The instance every caller shares, so that requests waiting on one reload share its budget.</summary>
    public static readonly EditorReloadRetry Shared = new(
        EditorReloadProbe.GetState, DefaultBudget, DefaultNotListedBudget, DefaultPollInterval);

    private readonly Func<string, EditorLinkState> _getState;
    private readonly TimeSpan _budget;
    private readonly TimeSpan _notListedBudget;
    private readonly TimeSpan _pollInterval;
    private readonly ConcurrentDictionary<string, Outage> _outages = new(StringComparer.Ordinal);

    // Kept after giving up, so that a command made of several requests waits for a missing package once.
    private readonly ConcurrentDictionary<string, DateTime> _notListedSince = new(StringComparer.Ordinal);

    internal EditorReloadRetry(
        Func<string, EditorLinkState> getState,
        TimeSpan budget,
        TimeSpan notListedBudget,
        TimeSpan pollInterval)
    {
        _getState = getState;
        _budget = budget;
        _notListedBudget = notListedBudget;
        _pollInterval = pollInterval;
    }

    /// <summary>Runs <paramref name="send"/> until it gets through, the Editor is gone, or the budget is spent.</summary>
    /// <param name="projectPath">The project whose Editor the command goes to.</param>
    /// <param name="command">The command's name, for messages.</param>
    /// <param name="isResendSafe">Whether the command may be sent again after its reply was lost.</param>
    /// <param name="send">Sends the command once.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task<PipelineCallResult> ExecAsync(
        string projectPath,
        string command,
        bool isResendSafe,
        Func<CancellationToken, Task<PipelineCallResult>> send,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var result = await send(cancellationToken);
            if (result.Ok || result.FailureKind == PipelineFailureKind.Other)
            {
                _outages.TryRemove(projectPath, out _);
                _notListedSince.TryRemove(projectPath, out _);
                return result;
            }

            if (result.FailureKind == PipelineFailureKind.ConnectionLost && !isResendSafe)
            {
                return result with
                {
                    Error = $"the connection to the Unity Editor broke while `{command}` was running, as a script reload does. "
                            + $"It may have taken effect; check before sending it again. ({result.Error})",
                };
            }

            var state = _getState(projectPath);
            if (state == EditorLinkState.Gone)
            {
                _outages.TryRemove(projectPath, out _);
                return result;
            }

            if (result.FailureKind == PipelineFailureKind.NotListed && state == EditorLinkState.Serving)
            {
                var since = _notListedSince.GetOrAdd(projectPath, _ => DateTime.UtcNow);
                if (DateTime.UtcNow - since >= _notListedBudget)
                {
                    _outages.TryRemove(projectPath, out _);
                    return result with
                    {
                        Error = "the Unity Editor is running, but it has no unifocl commands. Install the unifocl package with "
                                + $"`/init`, or fix the compile errors that keep it from loading. ({result.Error})",
                    };
                }
            }
            else
            {
                _notListedSince.TryRemove(projectPath, out _);
            }

            if (WaitedSoFar(projectPath) >= _budget)
            {
                return result with
                {
                    Error = $"the Unity Editor is still reloading scripts after {_budget.TotalSeconds:0}s. ({result.Error})",
                };
            }

            await Task.Delay(_pollInterval, cancellationToken);
        }
    }

    private TimeSpan WaitedSoFar(string projectPath)
    {
        var now = DateTime.UtcNow;
        var outage = _outages.AddOrUpdate(
            projectPath,
            _ => new Outage(now, now),
            (_, known) => now - known.LastSeenUtc > OutageMemory ? new Outage(now, now) : known with { LastSeenUtc = now });
        return now - outage.StartedUtc;
    }

    private readonly record struct Outage(DateTime StartedUtc, DateTime LastSeenUtc);
}
