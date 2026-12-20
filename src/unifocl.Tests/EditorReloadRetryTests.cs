using System.Diagnostics;
using Xunit;

public class EditorReloadRetryTests
{
    private const string Project = "/p";
    private const string NoInstance = "No Pipeline instance found for project: /p. Make sure Unity Editor is running";
    private const string NotListed = "No tool is named unifocl_bridge. Call one of the group tools listed.";
    private const string EmptyReply = "Failed to execute command 'x': Invalid response format from Pipeline server";

    // ── Classification ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(NoInstance)]
    [InlineData("Cannot connect to Unity Editor Pipeline server at 127.0.0.1:7800. Make sure the Editor is running.")]
    [InlineData("Error: Pipeline server returned 503 Service Unavailable: Server Busy. The Editor is still settling after startup (3s)")]
    [InlineData("Error: Pipeline server returned 400 Bad Request: Command Execution Failed. Dispatcher is shutting down")]
    [InlineData("Error: Pipeline server returned 400 Bad Request: Command Execution Failed. Dispatcher must be initialized first")]
    public void RefusedBeforeRunning_IsNotDelivered(string cliText)
    {
        Assert.Equal(PipelineFailureKind.NotDelivered, Classify(cliText));
    }

    [Theory]
    [InlineData(EmptyReply)]
    [InlineData("Failed to execute command 'inspect': Connection reset by server")]
    [InlineData("Failed to execute command 'inspect': Network error: socket hang up")]
    public void BrokenWhileRunning_IsConnectionLost(string cliText)
    {
        Assert.Equal(PipelineFailureKind.ConnectionLost, Classify(cliText));
    }

    [Theory]
    [InlineData("Error: Pipeline server returned 503 Service Unavailable: Server Busy. A modal dialog is currently open")]
    [InlineData("Error: Pipeline server returned 400 Bad Request: Command Execution Failed. No Pipeline here")]
    [InlineData("Error: Pipeline server returned 400 Bad Request: Command Execution Failed. Said: Cannot connect to Unity Editor Pipeline server at 1")]
    [InlineData("Pipeline command 'x' timed out after 1000ms")]
    [InlineData("`unifocl.cli ping` did not answer within 5 s.")]
    public void AnythingElse_IsNeverRetried(string cliText)
    {
        Assert.Equal(PipelineFailureKind.Other, Classify(cliText));
    }

    [Fact]
    public void EmptyToolList_IsNotListed()
    {
        Assert.Equal(PipelineFailureKind.NotListed, Classify(NotListed));
    }

    // ── Waiting ───────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NotDelivered_WhileReloading_WaitsAndGoesThrough(bool isResendSafe)
    {
        var link = new FakeLink(NoInstance, NoInstance, null);
        var result = await Retry(reloading: true).ExecAsync(Project, "x", isResendSafe, link.SendAsync, default);

        Assert.True(result.Ok);
        Assert.Equal(3, link.Sent);
    }

    [Fact]
    public async Task NotListed_WhileReloading_WaitsAndGoesThroughEvenForAnUnsafeCommand()
    {
        var link = new FakeLink(NotListed, NoInstance, NotListed, null);
        var result = await Retry(reloading: true).ExecAsync(Project, "project_command", isResendSafe: false, link.SendAsync, default);

        Assert.True(result.Ok);
        Assert.Equal(4, link.Sent);
    }

    [Fact]
    public async Task NotListed_WhileServing_GivesUpEarlyAndNamesThePackage()
    {
        var retry = new EditorReloadRetry(
            _ => EditorLinkState.Serving, TimeSpan.FromMinutes(5), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(1));
        var result = await retry
            .ExecAsync(Project, "x", isResendSafe: true, new FakeLink(NotListed).SendAsync, default)
            .WaitAsync(TimeSpan.FromSeconds(30));

        Assert.False(result.Ok);
        Assert.Contains("unifocl package", result.Error);
        Assert.Contains(NotListed, result.Error);

        // The next request of the same command does not wait again.
        var second = new FakeLink(NotListed);
        await retry.ExecAsync(Project, "x", isResendSafe: true, second.SendAsync, default);
        Assert.Equal(1, second.Sent);
    }

    [Fact]
    public async Task NoEditor_FailsAtOnceWithTheOriginalError()
    {
        var link = new FakeLink(NoInstance);
        var result = await Retry(reloading: false).ExecAsync(Project, "x", isResendSafe: true, link.SendAsync, default);

        Assert.Equal(NoInstance, result.Error);
        Assert.Equal(1, link.Sent);
    }

    [Fact]
    public async Task EditorDiesWhileWaiting_StopsWaiting()
    {
        var probes = 0;
        var retry = new EditorReloadRetry(
            _ => ++probes < 3 ? EditorLinkState.Reloading : EditorLinkState.Gone,
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMilliseconds(1));
        var link = new FakeLink(NoInstance);
        var result = await retry.ExecAsync(Project, "x", isResendSafe: true, link.SendAsync, default);

        Assert.Equal(NoInstance, result.Error);
        Assert.Equal(3, link.Sent);
    }

    [Fact]
    public async Task ConnectionLost_UnsafeCommandIsSentOnceAndSaysItMayHaveRun()
    {
        var link = new FakeLink(EmptyReply, null);
        var result = await Retry(reloading: true).ExecAsync(Project, "inspect", isResendSafe: false, link.SendAsync, default);

        Assert.False(result.Ok);
        Assert.Equal(1, link.Sent);
        Assert.Contains("may have taken effect", result.Error);
    }

    [Fact]
    public async Task ConnectionLost_SafeCommandIsSentAgain()
    {
        var link = new FakeLink(EmptyReply, NoInstance, null);
        var result = await Retry(reloading: true).ExecAsync(Project, "compile_status", isResendSafe: true, link.SendAsync, default);

        Assert.True(result.Ok);
        Assert.Equal(3, link.Sent);
    }

    [Fact]
    public async Task CommandError_IsReturnedWithoutAskingForTheEditor()
    {
        var retry = new EditorReloadRetry(
            _ => throw new InvalidOperationException("probed"), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.Zero);
        var link = new FakeLink("Object not found");
        var result = await retry.ExecAsync(Project, "x", isResendSafe: true, link.SendAsync, default);

        Assert.Equal("Object not found", result.Error);
        Assert.Equal(1, link.Sent);
    }

    [Fact]
    public async Task BudgetSpent_SaysTheEditorIsStillReloading()
    {
        var link = new FakeLink(NoInstance);
        var result = await Retry(reloading: true, budgetMs: 50).ExecAsync(Project, "x", isResendSafe: true, link.SendAsync, default);

        Assert.False(result.Ok);
        Assert.Contains("still reloading scripts", result.Error);
    }

    [Fact]
    public async Task Cancellation_EndsTheWait()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var link = new FakeLink(NoInstance);
        var clock = Stopwatch.StartNew();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Retry(reloading: true).ExecAsync(Project, "x", isResendSafe: true, link.SendAsync, cts.Token));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10));
    }

    // ── Which commands may be sent twice ──────────────────────────────────────

    [Theory]
    [InlineData("POST", "/hierarchy/command", "{}", false)]
    [InlineData("POST", "/inspect", "{}", false)]
    [InlineData("POST", "/project/command", """{"requestId":"r1"}""", false)]
    [InlineData("POST", "/mcp/unifocl_project_command", "{}", false)]
    [InlineData("POST", "/runtime/exec", "{}", false)]
    [InlineData("GET", "/runtime/watch/poll", null, false)]
    [InlineData("POST", "/project/mutation/submit", """{"action":"mk"}""", false)]
    [InlineData("POST", "/project/mutation/submit", "not json", false)]
    [InlineData("POST", "/project/mutation/submit", """{"requestId":"r1"}""", true)]
    [InlineData("GET", "/compile/status", null, true)]
    [InlineData("GET", "/hierarchy/snapshot", null, true)]
    public void OnlyReadsAndDeduplicatedSubmitsAreResendSafe(string method, string path, string? body, bool expected)
    {
        Assert.Equal(expected, EditorLinkRoutes.Resolve(method, path, null, body)!.IsResendSafe);
    }

    [Fact]
    public void PingIsAProbe()
    {
        Assert.True(EditorLinkRoutes.Resolve("GET", "/ping", null, null)!.IsProbe);
        Assert.False(EditorLinkRoutes.Resolve("GET", "/compile/status", null, null)!.IsProbe);
    }

    // ── Telling a reload from a dead Editor ───────────────────────────────────

    [Fact]
    public void Probe_NeedsAHeldLockAndAnEditorThatServedCommands()
    {
        var project = Directory.CreateTempSubdirectory("unifocl-reload-probe-").FullName;
        try
        {
            Assert.Equal(EditorLinkState.Gone, EditorReloadProbe.GetState(project));

            var lockFile = Path.Combine(Directory.CreateDirectory(Path.Combine(project, "Temp")).FullName, "UnityLockfile");
            var descriptorFolder = Directory.CreateDirectory(Path.Combine(project, "Library", "Pipeline")).FullName;
            File.WriteAllText(lockFile, string.Empty);
            var started = DateTime.UtcNow.AddMinutes(-5);
            File.SetLastWriteTimeUtc(lockFile, started);

            // A crashed Editor leaves the file behind, unlocked.
            Assert.Equal(EditorLinkState.Gone, EditorReloadProbe.GetState(project));

            using (File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.Equal(EditorLinkState.Reloading, EditorReloadProbe.GetState(project));
                File.WriteAllText(Path.Combine(descriptorFolder, ".unity-pipeline-port"), "{}");
                Assert.Equal(EditorLinkState.Serving, EditorReloadProbe.GetState(project));

                // The folder is left from an earlier Editor: this one has not served commands yet.
                Directory.SetLastWriteTimeUtc(descriptorFolder, started.AddMinutes(-5));
                Assert.Equal(EditorLinkState.Gone, EditorReloadProbe.GetState(project));
            }
        }
        finally
        {
            Directory.Delete(project, recursive: true);
        }
    }

    private static PipelineFailureKind Classify(string cliText) =>
        PipelineCallResult.CliFailure(PipelineOutput.ParseError(cliText, "command failed")).FailureKind;

    private static EditorReloadRetry Retry(bool reloading, int budgetMs = 60_000) =>
        new(
            _ => reloading ? EditorLinkState.Reloading : EditorLinkState.Gone,
            TimeSpan.FromMilliseconds(budgetMs),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMilliseconds(1));

    /// <summary>Answers each send with the next error, or success for null. The last one repeats.</summary>
    private sealed class FakeLink(params string?[] answers)
    {
        public int Sent { get; private set; }

        public Task<PipelineCallResult> SendAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var error = answers[Math.Min(Sent++, answers.Length - 1)];
            return Task.FromResult(error is null ? PipelineCallResult.Success(default) : PipelineCallResult.CliFailure(error));
        }
    }
}
