using Xunit;

/// <summary>How a <c>unity test</c> run is started and how its outcome is read.</summary>
public class UnityTestRunTests
{
    private const string Log = "/p/Game/Logs/unifocl-test/unity-editmode.log";

    private static UnityCommandTransport.ProcessRun Run(int exitCode, string stdout = "", string stderr = "", bool timedOut = false) =>
        new(exitCode, stdout, stderr, timedOut);

    private static TestRunResult Result(int total, int failed = 0) => new(total, total - failed, failed, 0, 1, "/p", []);

    [Fact]
    public void ArgumentsRunTheResolvedEditorThroughTheUnityCli()
    {
        var args = TestCommandService.BuildTestRunArguments(
            "/p/My Game",
            "/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity",
            TestPlatform.PlayMode,
            "/p/My Game/Logs/unifocl-test/test-results-playmode.xml",
            TimeSpan.FromSeconds(90.2));

        Assert.Equal("test", args[0]);
        Assert.Equal(Path.GetFullPath("/p/My Game"), args[1]);
        Assert.Equal("PlayMode", args[args.IndexOf("--mode") + 1]);
        Assert.Equal("/p/My Game/Logs/unifocl-test/test-results-playmode.xml", args[args.IndexOf("--output") + 1]);
        Assert.Equal("91", args[args.IndexOf("--timeout") + 1]);
        Assert.Equal("/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app", args[args.IndexOf("--editor-path") + 1]);
        Assert.Contains("--non-interactive", args);
        Assert.Equal(["--", "-nographics"], args[^2..]);
    }

    [Theory]
    [InlineData("/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity", "/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app")]
    [InlineData("/home/me/Unity/Hub/Editor/6000.6.6f1/Editor/Unity", "/home/me/Unity/Hub/Editor/6000.6.6f1/Editor/Unity")]
    [InlineData(@"C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe", @"C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe")]
    public void EditorPathIsTheBundleOnMacOnly(string editorPath, string expected)
    {
        Assert.Equal(expected, UnityEditorPathService.ToUnityCliEditorPath(editorPath));
    }

    [Fact]
    public void OpenPassesTheResolvedEditorOnlyWhenGiven()
    {
        var args = UnityEditorLifecycle.BuildOpenArguments("/p/Game", false, TimeSpan.FromSeconds(60), "/p/editor.log", "/e/Unity.app/Contents/MacOS/Unity");
        Assert.Equal("/e/Unity.app", args[args.IndexOf("--editor-path") + 1]);

        Assert.DoesNotContain("--editor-path", UnityEditorLifecycle.BuildOpenArguments("/p/Game", false, TimeSpan.FromSeconds(60), "/p/editor.log"));
    }

    [Theory]
    [InlineData(0, false, 3, 0, true)]   // all passed
    [InlineData(8, false, 3, 1, true)]   // failing tests are a verdict, not an error
    [InlineData(0, false, 0, 0, true)]   // a project without tests
    [InlineData(0, false, 3, 1, true)]   // the results decide that this one is not a pass
    [InlineData(8, false, 3, 0, false)]  // the CLI says tests failed, the results do not show it
    [InlineData(14, false, 3, 0, false)] // timed out with results that look like a pass
    [InlineData(14, false, 3, 1, false)]
    [InlineData(-1, true, 3, 0, false)]
    [InlineData(6, false, 3, 0, false)]
    [InlineData(143, false, 3, 0, false)]
    [InlineData(14, false, 0, 0, false)] // stopped with a truncated results file
    [InlineData(6, false, 0, 0, false)]
    [InlineData(8, false, 0, 0, false)]
    [InlineData(-1, true, 0, 0, false)]
    public void ARunIsCompletedWhenItHasAVerdict(int exitCode, bool timedOut, int total, int failed, bool expected)
    {
        Assert.Equal(expected, TestCommandService.IsCompletedRun(Run(exitCode, timedOut: timedOut), Result(total, failed)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(6)]
    public void ARunWithoutAResultsFileIsNeverCompleted(int exitCode)
    {
        Assert.False(TestCommandService.IsCompletedRun(Run(exitCode), null));
    }

    [Fact]
    public void TimeoutsSayThatUnityWasKilled()
    {
        var byCli = TestCommandService.BuildFailureMessage(
            Run(14, """{"success":false,"errors":[{"code":"TEST_TIMED_OUT","message":"timed out"}]}""", "Entering Playmode"), null, Log);
        Assert.StartsWith("Unity was killed after exceeding the timeout", byCli);
        Assert.Contains("Entering Playmode", byCli);
        Assert.Contains(Log, byCli);

        Assert.StartsWith("Unity was killed after exceeding the timeout", TestCommandService.BuildFailureMessage(Run(-1, timedOut: true), null, Log));
    }

    [Theory]
    [InlineData(14, false, "Unity was killed after exceeding the timeout")]
    [InlineData(-1, true, "Unity was killed after exceeding the timeout")]
    [InlineData(6, false, "`unity test` exited with code 6 before the run was complete")]
    public void InterruptedRunsMentionTheCountsOfIncompleteResults(int exitCode, bool timedOut, string expectedStart)
    {
        var message = TestCommandService.BuildFailureMessage(Run(exitCode, timedOut: timedOut), Result(3), Log);

        Assert.StartsWith($"{expectedStart} (incomplete results: total=3 passed=3 failed=0 skipped=0)", message);
    }

    [Fact]
    public void TestsFailedWithoutAFailureInTheResultsIsExplained()
    {
        var message = TestCommandService.BuildFailureMessage(Run(8), Result(3), Log);

        Assert.Contains("exited with code 8", message);
        Assert.Contains("the results show no failure (total=3 passed=3 failed=0 skipped=0)", message);
    }

    [Fact]
    public void CompileErrorsAreShownInsteadOfTheLogTail()
    {
        var message = TestCommandService.BuildFailureMessage(
            Run(
                6,
                """{"success":false,"errors":[{"code":"TEST_RUN_ERROR","message":"Unity process exited with code 1."}]}""",
                "Assets/A.cs(1,2): error CS1002: ; expected\nScripts have compiler errors.\n[usbmuxd] Listen thread exiting\n"),
            null,
            Log);

        Assert.Contains("code 6", message);
        Assert.Contains("Unity process exited with code 1.", message);
        Assert.Contains("error CS1002", message);
        Assert.DoesNotContain("usbmuxd", message);
    }

    [Theory]
    [InlineData("""{"success":false,"errors":[{"code":"COMMAND_FAILED","message":"The project is already open in a running Editor."}]}""", "")]
    [InlineData("", "Multiple Unity instances cannot open the same project.")]
    public void AnOpenProjectIsReportedAsTheLock(string stdout, string stderr)
    {
        Assert.Contains("already has this project open", TestCommandService.BuildFailureMessage(Run(6, stdout, stderr), null, Log));
    }

    [Fact]
    public void FailedOpenForAListingNamesTheCompileErrors()
    {
        var message = TestCommandService.DescribeOpenFailure(
            new EditorOpenResult(false, 1, false, "OPEN_EDITOR_EXITED_BEFORE_READY", "the Editor exited", ["A.cs(1,1): error CS0103: x"]));

        Assert.Contains("the Editor exited", message);
        Assert.Contains("error CS0103", message);
    }

    // ── RunAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task RunAsyncStreamsLinesAndKeepsBothStreams()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var lines = new List<string>();
        var run = await UnityCommandTransport.RunAsync(
            "/bin/sh", ["-c", "echo one; echo two; echo problem >&2; exit 8"], TimeSpan.FromSeconds(20), CancellationToken.None, lines.Add);

        Assert.Equal(8, run.ExitCode);
        Assert.False(run.TimedOut);
        Assert.Equal(["one", "two"], lines);
        Assert.Equal("problem", run.Stderr.Trim());
    }

    [Fact]
    public async Task RunAsyncKillsChildrenAtTheLimitAndKeepsTheOutput()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        // The child stands for the Editor that the Unity CLI starts.
        var run = await UnityCommandTransport.RunAsync(
            "/bin/sh", ["-c", "sleep 60 & echo $!; wait"], TimeSpan.FromSeconds(1), CancellationToken.None);

        Assert.True(run.TimedOut);
        Assert.True(HasExited(int.Parse(run.Stdout.Trim())));
    }

    [Fact]
    public async Task RunAsyncKillsChildrenOnCancellation()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var childPid = new TaskCompletionSource<int>();
        using var cancellation = new CancellationTokenSource();
        var run = UnityCommandTransport.RunAsync(
            "/bin/sh", ["-c", "sleep 60 & echo $!; wait"], TimeSpan.FromSeconds(30), cancellation.Token, line => childPid.TrySetResult(int.Parse(line)));
        var pid = await childPid.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.True(HasExited(pid));
    }

    private static bool HasExited(int pid)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById(pid);
                if (process.HasExited)
                {
                    return true;
                }
            }
            catch (ArgumentException)
            {
                return true;
            }

            Thread.Sleep(100);
        }

        return false;
    }
}
