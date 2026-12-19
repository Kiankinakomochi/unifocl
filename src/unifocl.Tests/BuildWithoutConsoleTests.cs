using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Xunit;

/// <summary>
/// Covers the build paths used when nobody can press a key: MCP, agentic exec and redirected stdin.
/// </summary>
public class BuildWithoutConsoleTests
{
    private const string STARTED_AT = "2026-01-01T00:00:00Z";

    [Theory]
    [InlineData(true, "done")]
    [InlineData(false, "run failed: no enabled scenes")]
    public async Task Wait_PollsUntilFinished_AndReturnsTheRealResult(bool success, string message)
    {
        using var editor = new FakeEditor(
            Status(running: true),
            Status(running: true),
            Status(running: false, success, message));
        var logs = new List<string>();

        var status = await new BuildCommandService().WaitForBuildWithoutConsoleAsync(
            editor.Port, TimeSpan.FromSeconds(10), logs.Add);

        Assert.NotNull(status);
        Assert.Equal(success, status.Success);
        Assert.Equal(message, status.Message);
        Assert.Empty(logs);
    }

    [Fact]
    public async Task Wait_SurvivesAShortOutage()
    {
        using var editor = new FakeEditor(Status(running: true), null, Status(running: false, success: true));

        var status = await new BuildCommandService().WaitForBuildWithoutConsoleAsync(
            editor.Port, TimeSpan.FromSeconds(10), _ => { });

        Assert.True(status?.Success);
    }

    [Fact]
    public async Task Wait_StopsWithAnError_WhenTheEditorStaysUnreachable()
    {
        var logs = new List<string>();

        var status = await new BuildCommandService().WaitForBuildWithoutConsoleAsync(
            GetFreePort(), TimeSpan.FromSeconds(1), logs.Add);

        Assert.Null(status);
        var (errors, _, _, _) = CliAgenticIssueService.ParseAgenticIssuesFromLogs(logs);
        Assert.Equal("E_TIMEOUT", Assert.Single(errors).Code);
    }

    [Fact]
    public async Task Wait_ReportsAnUnknownResult_WhenTheEditorResetItsBuildState()
    {
        using var editor = new FakeEditor(Status(running: true), Status(running: false, startedAt: string.Empty));
        var logs = new List<string>();

        var status = await new BuildCommandService().WaitForBuildWithoutConsoleAsync(
            editor.Port, TimeSpan.FromSeconds(10), logs.Add);

        Assert.Null(status);
        Assert.Contains("result is unknown", Assert.Single(logs));
        Assert.NotEmpty(CliAgenticIssueService.ParseAgenticIssuesFromLogs(logs).Errors);
    }

    [Fact]
    public void LogSnapshot_PrintsTheLastLinesOnce()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(path, Enumerable.Range(1, 250).Select(i => $"00:00:00|info|line {i}."));
            var logs = new List<string>();

            BuildLogTailService.WriteSnapshot(path, "Build Logs", logs.Add);

            Assert.Contains(logs, line => line.Contains("last 200 of 250"));
            Assert.DoesNotContain(logs, line => line.Contains("line 50."));
            Assert.Contains("line 51.", logs[2]);
            Assert.Contains("line 250.", logs[^1]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string Status(
        bool running, bool success = false, string message = "", string startedAt = STARTED_AT) =>
        JsonSerializer.Serialize(new { running, success, message, startedAtUtc = startedAt, step = "", kind = "run" });

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    /// <summary>Serves the given /build/status replies in order, repeating the last. Null answers HTTP 503.</summary>
    private sealed class FakeEditor : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly string?[] _replies;

        public FakeEditor(params string?[] replies)
        {
            _replies = replies;
            Port = GetFreePort();
            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Start();
            _ = ServeAsync();
        }

        public int Port { get; }

        public void Dispose() => _listener.Close();

        private async Task ServeAsync()
        {
            for (var index = 0; ; index++)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                var reply = _replies[Math.Min(index, _replies.Length - 1)];
                context.Response.StatusCode = reply is null ? 503 : 200;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(reply ?? string.Empty));
                context.Response.Close();
            }
        }
    }
}
