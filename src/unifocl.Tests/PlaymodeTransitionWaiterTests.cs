using Xunit;

public class PlaymodeTransitionWaiterTests
{
    private static readonly PlaymodeStateDto Editing = new(false, false, false, false, null);
    private static readonly PlaymodeStateDto Entering = new(false, true, false, false, null);
    private static readonly PlaymodeStateDto Playing = new(true, false, false, false, null);
    private static readonly PlaymodeStateDto Exiting = new(true, true, false, false, null);

    private static readonly ProjectCommandResponseDto Requested = new(true, "entering Play Mode", "playmode-transition", null);

    private int _polls;

    [Fact]
    public async Task Start_SucceedsOnlyOnceTheEditorIsPlaying()
    {
        var result = await RunAsync("playmode-start", Requested, Editing, Entering, Entering, Playing);

        Assert.True(result.Ok, result.Message);
        Assert.Equal("entered Play Mode", result.Message);
        Assert.Equal(4, _polls);
    }

    [Fact]
    public async Task Stop_SucceedsOnlyOnceTheEditorIsBackInEditMode()
    {
        var result = await RunAsync("playmode-stop", Requested, Playing, Exiting, Editing);

        Assert.True(result.Ok, result.Message);
        Assert.Equal("exited Play Mode", result.Message);
        Assert.Equal(3, _polls);
    }

    [Fact]
    public async Task UnansweredPolls_AreAReloadAndNotAFailure()
    {
        var result = await RunAsync("playmode-start", Requested, Entering, null, null, null, Playing);

        Assert.True(result.Ok, result.Message);
        Assert.Equal(5, _polls);
    }

    [Fact]
    public async Task Compiling_IsWaitedForAndNotARefusal()
    {
        var compiling = Editing with { IsCompiling = true };
        var states = Enumerable.Repeat<PlaymodeStateDto?>(compiling, 30).Append(Playing).ToArray();

        var result = await RunAsync("playmode-start", Requested, states);

        Assert.True(result.Ok, result.Message);
    }

    [Fact]
    public async Task CompileErrors_AreReportedAsTheRefusal()
    {
        var broken = Editing with { CompileFailed = true, CompileErrors = ["Assets/Bad.cs(1,1): error CS0029: nope"] };

        var result = await RunAsync("playmode-start", Requested, Entering, broken);

        Assert.False(result.Ok);
        Assert.Contains("compile errors", result.Message);
        Assert.Contains("CS0029", result.Message);
    }

    [Fact]
    public async Task FallingBackToEditMode_IsARefusal()
    {
        var result = await RunAsync("playmode-start", Requested, Entering, null, Editing);

        Assert.False(result.Ok);
        Assert.Contains("back in Edit Mode", result.Message);
    }

    [Fact]
    public async Task StopThatLeavesTheEditorPlaying_IsARefusal()
    {
        var result = await RunAsync("playmode-stop", Requested, Playing);

        Assert.False(result.Ok);
        Assert.Contains("still in Play Mode", result.Message);
    }

    [Theory]
    [InlineData(true, "not answering")]
    [InlineData(false, "still changing")]
    public async Task Timeout_SaysTheTransitionHasNotFinished(bool silent, string reason)
    {
        var result = await RunAsync("playmode-start", Requested, silent ? null : Entering);

        Assert.False(result.Ok);
        Assert.Contains("has not finished", result.Message);
        Assert.Contains(reason, result.Message);

        var (errors, _, _, _) = CliAgenticIssueService.ParseAgenticIssuesFromLogs(
            [$"[red]playmode[/]: playmode-start failed — {result.Message}"]);
        Assert.Equal("E_TIMEOUT", Assert.Single(errors).Code);
    }

    [Fact]
    public async Task OlderEditorPackage_IsNotReportedAsSuccess()
    {
        var result = await RunAsync("playmode-start", Requested with { Kind = "playmode" }, Playing);

        Assert.False(result.Ok);
        Assert.Contains("/init", result.Message);
        Assert.Equal(0, _polls);
    }

    [Fact]
    public async Task RejectionsAndDryRuns_PassThroughWithoutPolling()
    {
        var rejected = new ProjectCommandResponseDto(false, "already in Play Mode", null, null);
        var dryRun = new ProjectCommandResponseDto(true, "dry-run accepted", "dry-run", null);

        Assert.Same(rejected, await RunAsync("playmode-start", rejected, Playing));
        Assert.Same(dryRun, await RunAsync("playmode-start", dryRun, Editing));
        Assert.Equal(0, _polls);
    }

    [Theory]
    [InlineData("playmode-start", true)]
    [InlineData("playmode-stop", true)]
    [InlineData("playmode-pause", false)]
    [InlineData("playmode-resume", false)]
    [InlineData("playmode-step", false)]
    [InlineData("compile-request", false)]
    public void OnlyStartAndStopAreWaitedFor(string action, bool expected)
    {
        Assert.Equal(expected, PlaymodeTransitionWaiter.Handles(action));
    }

    /// <summary>Feeds the states in order, then repeats the last one.</summary>
    private Task<ProjectCommandResponseDto> RunAsync(
        string action,
        ProjectCommandResponseDto response,
        params PlaymodeStateDto?[] states)
    {
        var waiter = new PlaymodeTransitionWaiter(
            () => Task.FromResult(states[Math.Min(_polls++, states.Length - 1)]),
            timeout: TimeSpan.FromMilliseconds(1500),
            pollInterval: TimeSpan.FromMilliseconds(5),
            refusalGrace: TimeSpan.FromMilliseconds(100));
        return waiter.CompleteAsync(action, response);
    }
}
