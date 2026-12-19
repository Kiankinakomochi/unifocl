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

    private static int FindFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
