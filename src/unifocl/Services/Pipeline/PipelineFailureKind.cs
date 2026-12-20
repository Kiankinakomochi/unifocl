/// <summary>What a failed Pipeline call says about whether the Editor got the command.</summary>
internal enum PipelineFailureKind
{
    /// <summary>The Editor answered, the call timed out, or the cause has nothing to do with the link.</summary>
    Other,

    /// <summary>The command never started: no server answered, or the server turned it away first.</summary>
    NotDelivered,

    /// <summary>
    /// The command never started, because <c>unity mcp</c> does not list it. Its list is empty while the
    /// Editor is away, and stays without it when the project lacks the unifocl package.
    /// </summary>
    NotListed,

    /// <summary>The link broke after the command was sent, so it may or may not have run.</summary>
    ConnectionLost,
}

/// <summary>
/// Reads the failure kind from the Unity CLI's error text, which is all <c>unity mcp</c> reports.
/// </summary>
/// <remarks>
/// The Unity CLI checks <c>/api/status</c> and <c>/api/commands</c> before it sends a command. Only a
/// failure of those checks, or a refused connection, reads "Cannot connect". A connection that breaks
/// after the command was sent reads "Failed to execute command '...': ...". Anything unknown is
/// <see cref="PipelineFailureKind.Other"/>, which is never retried.
/// </remarks>
internal static class PipelineFailureClassifier
{
    private static readonly string[] NotDeliveredPrefixes =
    [
        "No Pipeline instance found for project",
        "Cannot connect to Unity Editor Pipeline server at ",

        // Refused before dispatch, until the Editor is idle for the first time.
        "The Editor is still settling after startup",
    ];

    // The package's main-thread queue. The first is set on work that was still queued when the server
    // stopped, the second refuses work while the server goes down or comes up. Neither has started it.
    private static readonly string[] QueueRefusals =
    [
        "Dispatcher is shutting down",
        "Dispatcher must be initialized first",
    ];

    private const string NotListedPrefix = "No tool is named ";

    private const string SentPrefix = "Failed to execute command '";

    private static readonly string[] ConnectionLostCauses =
    [
        "': Connection reset by server",
        "': Network error: ",

        // The server closed the request while it stopped, so the reply was empty.
        "': Invalid response format from Pipeline server",
    ];

    /// <summary>The kind of a failure whose message is <paramref name="error"/>, as <see cref="PipelineOutput.ParseError"/> returns it.</summary>
    public static PipelineFailureKind Classify(string error)
    {
        if (NotDeliveredPrefixes.Any(prefix => error.StartsWith(prefix, StringComparison.Ordinal))
            || QueueRefusals.Contains(error, StringComparer.Ordinal))
        {
            return PipelineFailureKind.NotDelivered;
        }

        if (error.StartsWith(NotListedPrefix, StringComparison.Ordinal))
        {
            return PipelineFailureKind.NotListed;
        }

        return error.StartsWith(SentPrefix, StringComparison.Ordinal)
               && ConnectionLostCauses.Any(cause => error.Contains(cause, StringComparison.Ordinal))
            ? PipelineFailureKind.ConnectionLost
            : PipelineFailureKind.Other;
    }
}
