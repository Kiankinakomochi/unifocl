using System.Net;
using System.Net.Sockets;
using System.Text;
using Xunit;

public class DurableMutationResultTests
{
    [Fact]
    public async Task ResultEndpointDownAfterSuccess_IsPolledAgainInsteadOfReportedAsFailure()
    {
        // A compile request succeeds and then reloads the domain, which drops the next request.
        var port = FindFreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var resultRequests = 0;
        var server = Task.Run(async () =>
        {
            while (resultRequests < 2)
            {
                var context = await listener.GetContextAsync();
                var path = context.Request.Url!.AbsolutePath;
                var body = path switch
                {
                    "/project/mutation/submit" => """{"ok":true,"requestId":"r1","stage":"queued","message":"queued"}""",
                    "/project/mutation/status" => """{"requestId":"r1","active":false,"success":true,"stage":"succeeded"}""",
                    _ => """{"found":true,"completed":true,"success":true,"message":"done","responsePayload":"{\"ok\":true,\"message\":\"compile request submitted\",\"kind\":\"compile-request\"}"}"""
                };
                if (path == "/project/mutation/result" && ++resultRequests == 1)
                {
                    context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                }
                else
                {
                    await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(body));
                }

                context.Response.Close();
            }
        });

        var response = await HierarchyDaemonClient.ExecuteDurableMutationOverHttpAsync(
            port,
            new ProjectCommandRequestDto("compile-request", null, null, null, "r1"),
            TimeSpan.FromSeconds(10),
            onStatus: null);

        Assert.NotNull(response);
        Assert.True(response.Ok, response.Message);
        Assert.Equal("compile request submitted", response.Message);
        await server.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task SubmitFailure_IsReportedAndNotSentThroughTheLegacyTransport()
    {
        var paths = new List<string>();
        var response = await RunAgainstEditorAsync((path, _) =>
        {
            paths.Add(path);
            return (HttpStatusCode.BadGateway, "the Unity Editor is still reloading scripts after 120s.");
        });

        Assert.False(response.Ok);
        Assert.Contains("still reloading scripts", response.Message);
        Assert.Equal(["/project/mutation/submit"], paths);
    }

    [Fact]
    public async Task SubmitWithoutReply_IsFollowedByRequestIdAndNotRunAgain()
    {
        // The first submit gets no answer and is lost, as when a reload drops the main-thread queue.
        var submits = new List<string>();
        var legacy = 0;
        var response = await RunAgainstEditorAsync((path, body) =>
        {
            switch (path)
            {
                case "/project/mutation/submit":
                    submits.Add(body);
                    return submits.Count == 1
                        ? null
                        : (HttpStatusCode.OK, """{"ok":true,"requestId":"r1","stage":"queued","message":"queued"}""");
                case "/project/mutation/status":
                    return (HttpStatusCode.OK, submits.Count == 1
                        ? """{"requestId":"r1","active":false,"success":false,"stage":"not-found"}"""
                        : """{"requestId":"r1","active":false,"success":true,"stage":"succeeded"}""");
                case "/project/mutation/result":
                    return (HttpStatusCode.OK, """{"found":true,"completed":true,"success":true,"message":"done"}""");
                default:
                    legacy++;
                    return (HttpStatusCode.OK, "{}");
            }
        });

        Assert.True(response.Ok, response.Message);
        Assert.Equal(0, legacy);
        Assert.Equal(2, submits.Count);
        Assert.All(submits, body => Assert.Contains("\"r1\"", body));
    }

    /// <summary>Runs a project command against a server that answers with <paramref name="answer"/>; null never answers.</summary>
    private static async Task<ProjectCommandResponseDto> RunAgainstEditorAsync(Func<string, string, (HttpStatusCode, string)?> answer)
    {
        var port = FindFreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var server = Task.Run(async () =>
        {
            while (true)
            {
                var context = await listener.GetContextAsync();
                using var reader = new StreamReader(context.Request.InputStream);
                if (answer(context.Request.Url!.AbsolutePath, await reader.ReadToEndAsync()) is not { } reply)
                {
                    continue;
                }

                context.Response.StatusCode = (int)reply.Item1;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(reply.Item2));
                context.Response.Close();
            }
        });

        var response = await new HierarchyDaemonClient().ExecuteProjectCommandAsync(
            port,
            new ProjectCommandRequestDto("compile-request", null, null, null, "r1"));
        listener.Stop();
        await Assert.ThrowsAnyAsync<Exception>(() => server.WaitAsync(TimeSpan.FromSeconds(5)));
        return response;
    }

    private static int FindFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
