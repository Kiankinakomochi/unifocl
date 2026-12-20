using System.Text.Json;
using Xunit;

/// <summary>
/// Pins the log lines commands emit to the exec exit code the classifier derives from them.
/// </summary>
public class AgenticExitCodeTests
{
    private static (List<AgenticError> Errors, int ExitCode) Classify(params string[] logs)
    {
        var (errors, _, _, _) = CliAgenticIssueService.ParseAgenticIssuesFromLogs([.. logs]);
        return (errors, CliAgenticIssueService.ResolveExitCode(errors));
    }

    private static TestRunResult Run(int passed, int failed) =>
        new(passed + failed, passed, failed, 0, 24, "/project/Logs/unifocl-test", []);

    // ── test run ─────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("EditMode")]
    [InlineData("PlayMode")]
    public void PassingTestRun_ExitsZero(string platform)
    {
        var (errors, exitCode) = Classify(
            $"[grey]test[/]: running {platform} tests (timeout: 600s)...",
            TestCommandService.FormatRunSummary(platform, Run(passed: 3, failed: 0)),
            "[grey]test[/]: artifacts: /project/Logs/unifocl-test");

        Assert.Empty(errors);
        Assert.Equal(0, exitCode);
    }

    [Theory]
    [InlineData("EditMode")]
    [InlineData("PlayMode")]
    public void FailingTestRun_IsAValidationErrorNotAModeError(string platform)
    {
        var (errors, exitCode) = Classify(
            TestCommandService.FormatRunSummary(platform, Run(passed: 2, failed: 1)),
            "  [red]FAIL[/] Some.Fixture.Breaks");

        var error = Assert.Single(errors);
        Assert.Equal("E_VALIDATION", error.Code);
        Assert.Contains("failed=1", error.Message);
        Assert.Equal(2, exitCode);
    }

    // ── mode classification ──────────────────────────────────────────────────

    [Theory]
    [InlineData("[red]error[/]: open a project first with /open")]
    [InlineData("[red]error[/]: recorder: recorder.start requires Play mode")]
    [InlineData("[red]playmode[/]: playmode-start failed — stubbed bridge: playmode-start requires Bridge mode")]
    [InlineData("[red]error[/]: host-mode set is not supported")]
    public void GenuineContextErrors_KeepModeInvalid(string line)
    {
        var (errors, exitCode) = Classify(line);

        Assert.Equal("E_MODE_INVALID", Assert.Single(errors).Code);
        Assert.Equal(2, exitCode);
    }

    [Fact]
    public async Task TestAndCompileWithoutProject_ReportModeInvalid()
    {
        var logs = new List<string>();
        var session = new CliSessionState();

        await new TestCommandService().HandleTestCommandAsync("test run editmode", session, logs.Add);
        await new RuntimeCommandService().HandleCompileCommandAsync("/compile request", session, logs.Add);

        var (errors, exitCode) = Classify([.. logs]);
        Assert.Equal(["E_MODE_INVALID", "E_MODE_INVALID"], errors.Select(error => error.Code));
        Assert.Equal(2, exitCode);
    }

    // ── commands that need an open project or a running Editor ───────────────

    private static CliSessionState SessionWithoutEditor() =>
        new() { Mode = CliMode.Project, CurrentProjectPath = Path.Combine(Path.GetTempPath(), "unifocl-no-editor") };

    [Fact]
    public async Task CommandsWithoutARunningEditor_ExitNonZero()
    {
        var runtime = new DaemonRuntime(Path.Combine(Path.GetTempPath(), "unifocl-no-editor-runtime"));
        var control = new DaemonControlService();
        var commands = new Dictionary<string, Func<Action<string>, Task>>
        {
            ["playmode"] = log => new RuntimeCommandService().HandlePlaymodeCommandAsync("/playmode start", SessionWithoutEditor(), log),
            ["diag"] = log => new DiagCommandService().HandleDiagCommandAsync("/diag compile-errors", SessionWithoutEditor(), control, runtime, log),
            ["validate"] = log => new ValidateCommandService().HandleValidateCommandAsync("/validate scene-list", SessionWithoutEditor(), control, runtime, log),
        };

        foreach (var (name, run) in commands)
        {
            var logs = new List<string>();
            await run(logs.Add);

            var (errors, exitCode) = Classify([.. logs]);
            Assert.True(exitCode == 3, $"{name} exited {exitCode}: {string.Join(" | ", logs)}");
            Assert.Equal("E_UNITY_API", Assert.Single(errors).Code);
        }
    }

    [Fact]
    public void EvalWithoutARunningEditor_ReportsModeInvalid()
    {
        var (errors, exitCode) = Classify("[red]error[/]: eval: daemon is not attached — open a project first with /open");

        Assert.Equal("E_MODE_INVALID", Assert.Single(errors).Code);
        Assert.Equal(2, exitCode);
    }

    // ── lines that only pass text on ─────────────────────────────────────────

    [Theory]
    [InlineData("[green]build[/]: 0 failed")]
    [InlineData("  [white]Foo.Handles(\"failed\")[/] [grey](Some.Tests)[/]")]
    [InlineData("[white]error count: 0[/]")]
    public void SuccessAndPassThroughLines_AreNotErrors(string line)
    {
        Assert.Empty(Classify(line).Errors);
    }

    [Fact]
    public void ResponseJson_IsNotAnError()
    {
        Assert.Empty(Classify($"[{CliTheme.TextMuted}]  \"message\": \"login failed\",[/]").Errors);
    }

    [Fact]
    public void FailureAfterGreenText_IsStillAnError()
    {
        Assert.NotEmpty(Classify("[grey]build[/]: [green]upload[/] failed").Errors);
    }

    // ── compile request ──────────────────────────────────────────────────────

    [Fact]
    public void CompileRejectedByEditor_SaysRejectedAndExitsNonZero()
    {
        var line = RuntimeCommandService.FormatCompileRequestFailure(
            new ProjectCommandResponseDto(false, "Duplicate Assembly Definition names: A", "compile-request", null));

        Assert.Contains("rejected", line);
        Assert.Equal(2, Classify(line).ExitCode);
    }

    [Theory]
    [InlineData("daemon runtime restarted during project command (hint=domain reload)")]
    [InlineData("mutation request timed out after 90s (requestId=x)")]
    public void CompileReplyLost_DoesNotClaimRejectionAndExitsNonZero(string message)
    {
        var line = RuntimeCommandService.FormatCompileRequestFailure(
            new ProjectCommandResponseDto(false, message, null, null));

        Assert.DoesNotContain("rejected", line);
        Assert.Equal(3, Classify(line).ExitCode);
    }

    [Theory]
    [InlineData("success", 0)]
    [InlineData("errors", 2)]
    [InlineData("rejected", 2)]
    public void CompileWaitOutcome_DecidesExitCode(string outcome, int expectedExitCode)
    {
        var payload = JsonSerializer.Deserialize<CompilePersistedResultDto>(
            $$"""{"requestId":"r","outcome":"{{outcome}}","errorCount":1,"warningCount":0,"message":"m","errors":[{"message":"CS0103: x","file":"A.cs","line":1,"assembly":"A"}],"warnings":[]}""",
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var logs = new List<string>();

        RuntimeCommandService.ReportCompileResult(payload, logs.Add);

        Assert.Equal(expectedExitCode, Classify([.. logs]).ExitCode);
    }
}
