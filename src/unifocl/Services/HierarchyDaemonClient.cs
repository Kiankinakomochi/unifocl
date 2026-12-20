using System.Net.Http;
using System.Text;
using System.Text.Json;

internal sealed class HierarchyDaemonClient
{
    private static readonly HttpClient Http = EditorLinkHandler.CreateClient();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan ProjectCommandTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan UpmMutationTimeout = TimeSpan.FromSeconds(135);
    private static readonly TimeSpan BuildStatusTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SceneLoadTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan SceneLoadStatusInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MutationPollInterval = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan MutationPollBackoff = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan MutationPollMaxInterval = TimeSpan.FromMilliseconds(800);
    private const int SceneLoadRetryCount = 1;

    // Sprint 3/4.5: IExecTransportClient replaces the private IProjectMutationTransport.
    // Defaulting to HttpExecTransportClient; future sprints can inject UdsExecTransportClient.
    internal static IExecTransportClient MutationTransport = new HttpExecTransportClient();

    public async Task<HierarchySnapshotDto?> GetSnapshotAsync(int port)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var payload = await SendGetAsync($"http://127.0.0.1:{port}/hierarchy/snapshot");
            if (payload is null)
            {
                if (attempt < 2)
                {
                    await Task.Delay(180);
                    continue;
                }

                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<HierarchySnapshotDto>(payload, JsonOptions);
            }
            catch
            {
                if (attempt < 2)
                {
                    await Task.Delay(180);
                    continue;
                }

                return null;
            }
        }

        return null;
    }

    public async Task<HierarchyCommandResponseDto> ExecuteAsync(int port, HierarchyCommandRequestDto request)
    {
        var requestWithIntent = MutationIntentFactory.EnsureHierarchyIntent(request);
        string? linkError = null;
        var payload = await SendPostJsonAsync(
            $"http://127.0.0.1:{port}/hierarchy/command",
            requestWithIntent,
            error => linkError = error);
        if (payload is null)
        {
            return new HierarchyCommandResponseDto(false, linkError ?? "daemon did not return a hierarchy response", null, null);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<HierarchyCommandResponseDto>(payload, JsonOptions);
            return parsed ?? new HierarchyCommandResponseDto(false, "daemon returned empty hierarchy response", null, null);
        }
        catch
        {
            return new HierarchyCommandResponseDto(false, "daemon returned invalid hierarchy response", null, null);
        }
    }

    public async Task<HierarchySearchResponseDto?> SearchAsync(int port, HierarchySearchRequestDto request)
    {
        var payload = await SendPostJsonAsync($"http://127.0.0.1:{port}/hierarchy/find", request);
        if (payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<HierarchySearchResponseDto>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task<AssetIndexSyncResponseDto?> SyncAssetIndexAsync(int port, int knownRevision)
    {
        var uri = knownRevision <= 0
            ? $"http://127.0.0.1:{port}/asset-index"
            : $"http://127.0.0.1:{port}/asset-index?revision={knownRevision}";
        var payload = await SendGetAsync(uri);
        if (payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AssetIndexSyncResponseDto>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task<ProjectCommandResponseDto> ExecuteProjectCommandAsync(int port, ProjectCommandRequestDto request, Action<string>? onStatus = null)
    {
        var response = await DispatchProjectCommandAsync(port, request, onStatus);
        return PlaymodeTransitionWaiter.Handles(request.Action)
            ? await new PlaymodeTransitionWaiter(() => GetPlaymodeStateAsync(port)).CompleteAsync(request.Action, response, onStatus)
            : response;
    }

    private static async Task<ProjectCommandResponseDto> DispatchProjectCommandAsync(int port, ProjectCommandRequestDto request, Action<string>? onStatus)
    {
        request = MutationIntentFactory.EnsureProjectIntent(request);
        var requestId = string.IsNullOrWhiteSpace(request.RequestId) ? Guid.NewGuid().ToString("N") : request.RequestId!;
        var requestWithId = request with { RequestId = requestId };
        var isSceneLoad = request.Action.Equals("load-asset", StringComparison.OrdinalIgnoreCase);
        var isBuildDispatch = request.Action.StartsWith("build-", StringComparison.OrdinalIgnoreCase);
        var isUpmMutation = request.Action.Equals("upm-install", StringComparison.OrdinalIgnoreCase)
                            || request.Action.Equals("upm-remove", StringComparison.OrdinalIgnoreCase);
        var isProjectMutation = DaemonMutationActionCatalog.IsProjectMutation(request.Action);
        var timeout = isSceneLoad
            ? SceneLoadTimeout
            : (isBuildDispatch ? TimeSpan.FromSeconds(20) : (isUpmMutation ? UpmMutationTimeout : TimeSpan.FromSeconds(90)));

        var durable = await MutationTransport.ExecuteProjectCommandAsync(port, requestWithId, timeout, onStatus);
        if (durable is not null)
        {
            return durable;
        }

        onStatus?.Invoke("durable project command endpoints unavailable; falling back to legacy project command transport");
        var maxAttempts = isSceneLoad ? SceneLoadRetryCount + 1 : 1;
        if (isSceneLoad)
        {
            onStatus?.Invoke($"dispatching scene load request (timeout {timeout.TotalSeconds:0}s)");
        }

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (isSceneLoad)
            {
                onStatus?.Invoke($"scene load request attempt {attempt}/{maxAttempts}");
            }

            var result = await SendPostJsonWithDiagnosticsAsync(
                $"http://127.0.0.1:{port}/project/command",
                requestWithId,
                timeout,
                requestId: requestId,
                detectDaemonRestart: isProjectMutation || isUpmMutation,
                onProgress: elapsed =>
                {
                    if (isSceneLoad)
                    {
                        onStatus?.Invoke($"waiting for daemon response... {elapsed.TotalSeconds:0}s elapsed");
                    }
                });
            if (!string.IsNullOrWhiteSpace(result.Error))
            {
                var retrying = isSceneLoad && result.TimedOut && attempt < maxAttempts;
                if (retrying)
                {
                    onStatus?.Invoke("scene load timed out; retrying once");
                    continue;
                }

                return new ProjectCommandResponseDto(false, result.Error, null, null);
            }

            var payload = result.Payload;
            if (string.IsNullOrWhiteSpace(payload))
            {
                var retrying = isSceneLoad && attempt < maxAttempts;
                if (retrying)
                {
                    onStatus?.Invoke("daemon returned empty payload; retrying once");
                    continue;
                }

                return new ProjectCommandResponseDto(false, "project command request did not return a terminal response", null, null);
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<ProjectCommandResponseDto>(payload, JsonOptions);
                return parsed ?? new ProjectCommandResponseDto(false, "daemon returned empty project response", null, null);
            }
            catch
            {
                return new ProjectCommandResponseDto(false, "daemon returned invalid project response", null, null);
            }
        }

        return new ProjectCommandResponseDto(false, "daemon did not return a project response", null, null);
    }

    public async Task<BuildStatusDto?> GetBuildStatusAsync(int port)
    {
        var payload = await SendGetAsync($"http://127.0.0.1:{port}/build/status", BuildStatusTimeout);
        if (payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BuildStatusDto>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public async Task<CompileStatusDto?> GetCompileStatusAsync(int port)
    {
        var payload = await SendGetAsync($"http://127.0.0.1:{port}/compile/status", BuildStatusTimeout);
        if (payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<CompileStatusDto>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<PlaymodeStateDto?> GetPlaymodeStateAsync(int port)
    {
        var payload = await SendGetAsync($"http://127.0.0.1:{port}/playmode/state", BuildStatusTimeout);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PlaymodeStateDto>(payload, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool IsMcpTransportEnabledByPolicy()
    {
        return false;
    }

    public async Task<BuildLogChunkDto?> GetBuildLogChunkAsync(int port, long offset, int limit, bool errorsOnly)
    {
        var query = $"offset={Math.Max(0, offset)}&limit={Math.Clamp(limit, 1, 400)}&errorsOnly={errorsOnly.ToString().ToLowerInvariant()}";
        var payload = await SendGetAsync($"http://127.0.0.1:{port}/build/log?{query}", BuildStatusTimeout);
        if (payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BuildLogChunkDto>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    internal static async Task<ProjectCommandResponseDto?> ExecuteDurableMutationOverHttpAsync(
        int port,
        ProjectCommandRequestDto request,
        TimeSpan timeout,
        Action<string>? onStatus)
    {
        var submit = await SubmitMutationAsync(port, request);
        if (submit.EndpointMissing)
        {
            return null;
        }

        if (submit.Error is not null)
        {
            return new ProjectCommandResponseDto(false, submit.Error, null, null);
        }

        var accepted = submit.Accepted;
        if (accepted is null)
        {
            return new ProjectCommandResponseDto(false, "invalid mutation submit response from daemon", null, null);
        }

        if (!accepted.Ok)
        {
            return new ProjectCommandResponseDto(false, accepted.Message, null, null);
        }

        var requestId = string.IsNullOrWhiteSpace(accepted.RequestId) ? request.RequestId ?? string.Empty : accepted.RequestId;
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return new ProjectCommandResponseDto(false, "mutation submit response did not include requestId", null, null);
        }

        onStatus?.Invoke($"mutation accepted (requestId={requestId}, stage={accepted.Stage})");
        var startedAt = DateTime.UtcNow;
        var interval = MutationPollInterval;
        var shouldDelayBeforePoll = false;
        while (DateTime.UtcNow - startedAt <= timeout)
        {
            if (shouldDelayBeforePoll)
            {
                await Task.Delay(interval);
                interval = TimeSpan.FromMilliseconds(Math.Min(
                    interval.TotalMilliseconds + MutationPollBackoff.TotalMilliseconds,
                    MutationPollMaxInterval.TotalMilliseconds));
            }
            else
            {
                shouldDelayBeforePoll = true;
            }

            var statusPayload = await SendGetAsync($"http://127.0.0.1:{port}/project/mutation/status?requestId={Uri.EscapeDataString(requestId)}", BuildStatusTimeout);
            if (string.IsNullOrWhiteSpace(statusPayload))
            {
                continue;
            }

            ProjectCommandStatusDto? status;
            try
            {
                status = JsonSerializer.Deserialize<ProjectCommandStatusDto>(statusPayload, JsonOptions);
            }
            catch
            {
                status = null;
            }

            if (status is null)
            {
                continue;
            }

            if (submit.Unconfirmed && status.Stage == "not-found")
            {
                // The submit still waits for the Editor's main thread, or a script reload dropped it.
                // The Editor takes a request id once, so sending it again is safe either way.
                submit = await SubmitMutationAsync(port, request);
                if ((submit.Error ?? (submit.Accepted is { Ok: false } refused ? refused.Message : null)) is { } failure)
                {
                    return new ProjectCommandResponseDto(false, failure, null, null);
                }

                continue;
            }

            onStatus?.Invoke($"mutation status: {status.Stage} {status.Detail}".Trim());
            if (status.Active)
            {
                continue;
            }

            var resultPayload = await SendGetAsync($"http://127.0.0.1:{port}/project/mutation/result?requestId={Uri.EscapeDataString(requestId)}", BuildStatusTimeout);
            if (string.IsNullOrWhiteSpace(resultPayload))
            {
                // The command may have triggered the domain reload that just took the endpoint down. The
                // editor keeps the result on disk and serves it again once the reload is over.
                continue;
            }

            ProjectCommandResultDto? result;
            try
            {
                result = JsonSerializer.Deserialize<ProjectCommandResultDto>(resultPayload, JsonOptions);
            }
            catch
            {
                result = null;
            }

            if (result is null || !result.Found)
            {
                return new ProjectCommandResponseDto(false, $"mutation completed but result lookup failed (requestId={requestId})", null, null);
            }

            if (!result.Completed)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(result.ResponsePayload))
            {
                return new ProjectCommandResponseDto(result.Success, result.Message, null, null);
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<ProjectCommandResponseDto>(result.ResponsePayload, JsonOptions);
                return parsed ?? new ProjectCommandResponseDto(result.Success, result.Message, null, null);
            }
            catch
            {
                return new ProjectCommandResponseDto(result.Success, result.Message, null, null);
            }
        }

        return new ProjectCommandResponseDto(false, $"mutation request timed out after {(int)timeout.TotalSeconds}s (requestId={requestId})", null, null);
    }

    /// <summary>
    /// Submits a mutation. Only an Editor without the endpoint sends the caller to the legacy transport:
    /// after any other failure the request may be queued, and the legacy transport would run it again.
    /// </summary>
    private static async Task<MutationSubmit> SubmitMutationAsync(int port, ProjectCommandRequestDto request)
    {
        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json");
            using var response = await EditorLinkHandler.SendAsync(
                Http, HttpMethod.Post, $"http://127.0.0.1:{port}/project/mutation/submit", content, DefaultRequestTimeout);
            var body = (await response.Content.ReadAsStringAsync()).Trim();
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new MutationSubmit(null, null, EndpointMissing: true);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new MutationSubmit(null, $"daemon returned HTTP {(int)response.StatusCode}: {body}");
            }

            return new MutationSubmit(JsonSerializer.Deserialize<ProjectCommandAcceptedDto>(body, JsonOptions), null);
        }
        catch (OperationCanceledException) when (!string.IsNullOrWhiteSpace(request.RequestId))
        {
            // The Editor's main thread is busy, for example compiling, and takes the request when it is
            // free. The request id is ours, so its status can be followed without the reply.
            return new MutationSubmit(
                new ProjectCommandAcceptedDto(true, request.RequestId, request.Action, false, "submitted", "waiting for the Editor"),
                null,
                Unconfirmed: true);
        }
        catch (JsonException)
        {
            return new MutationSubmit(null, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            return new MutationSubmit(null, $"daemon project command request failed: {ex.Message}");
        }
    }

    private readonly record struct MutationSubmit(
        ProjectCommandAcceptedDto? Accepted,
        string? Error,
        bool EndpointMissing = false,
        bool Unconfirmed = false);

    /// <summary>
    /// With <paramref name="timeout"/> the call ends by then whatever happens, which suits polling.
    /// Without it, a script reload in the Editor is waited out.
    /// </summary>
    private static async Task<string?> SendGetAsync(string uri, TimeSpan? timeout = null)
    {
        try
        {
            using var cts = timeout is { } limit ? new CancellationTokenSource(limit) : new CancellationTokenSource();
            var response = await EditorLinkHandler.SendAsync(
                Http, HttpMethod.Get, uri, content: null, timeout ?? DefaultRequestTimeout, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return (await response.Content.ReadAsStringAsync(cts.Token)).Trim();
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> SendPostJsonAsync<T>(string uri, T payload, Action<string>? onError = null)
    {
        try
        {
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await EditorLinkHandler.SendAsync(Http, HttpMethod.Post, uri, content, DefaultRequestTimeout);
            var body = (await response.Content.ReadAsStringAsync()).Trim();
            if (!response.IsSuccessStatusCode)
            {
                onError?.Invoke(body.Length > 0 ? body : $"daemon returned HTTP {(int)response.StatusCode}");
                return null;
            }

            return body;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<ProjectCommandTransportResult> SendPostJsonWithDiagnosticsAsync<T>(
        string uri,
        T payload,
        TimeSpan timeout,
        string? requestId = null,
        bool detectDaemonRestart = false,
        Action<TimeSpan>? onProgress = null)
    {
        try
        {
            using var cts = new CancellationTokenSource(timeout);
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var requestStarted = DateTime.UtcNow;
            var initialRuntimeId = detectDaemonRestart
                ? await ProbeDaemonRuntimeIdAsync(uri)
                : null;
            var responseTask = Http.PostAsync(uri, content, cts.Token);

            while (!responseTask.IsCompleted)
            {
                await Task.Delay(SceneLoadStatusInterval, cts.Token);
                if (responseTask.IsCompleted)
                {
                    break;
                }

                onProgress?.Invoke(DateTime.UtcNow - requestStarted);
                if (!string.IsNullOrWhiteSpace(requestId))
                {
                    var status = await ProbeProjectCommandStatusAsync(uri, requestId);
                    if (status is not null && !status.Active && !string.IsNullOrWhiteSpace(status.FinishedAtUtc))
                    {
                        if (status.Success)
                        {
                            try
                            {
                                cts.Cancel();
                            }
                            catch
                            {
                            }

                            return new ProjectCommandTransportResult(
                                null,
                                $"daemon project command completed successfully but response channel was interrupted (requestId={requestId}, stage={status.Stage}, detail={status.Detail})",
                                true);
                        }

                        if (!string.IsNullOrWhiteSpace(status.Detail))
                        {
                            return new ProjectCommandTransportResult(
                                null,
                                $"daemon project command failed before response was returned (requestId={requestId}, stage={status.Stage}, detail={status.Detail})",
                                false);
                        }
                    }
                }

                if (!detectDaemonRestart || string.IsNullOrWhiteSpace(initialRuntimeId))
                {
                    continue;
                }

                var runtimeId = await ProbeDaemonRuntimeIdAsync(uri);
                if (string.IsNullOrWhiteSpace(runtimeId))
                {
                    continue;
                }

                if (!runtimeId.Equals(initialRuntimeId, StringComparison.Ordinal))
                {
                    try
                    {
                        cts.Cancel();
                    }
                    catch
                    {
                    }

                    return new ProjectCommandTransportResult(
                        null,
                        $"daemon runtime restarted during project command (runtime={initialRuntimeId}->{runtimeId}, endpoint={uri}, hint=domain reload interrupted in-flight response; verify resulting package state)",
                        true);
                }
            }

            var response = await responseTask;
            var body = (await response.Content.ReadAsStringAsync(cts.Token)).Trim();
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                if (string.IsNullOrWhiteSpace(body))
                {
                    return new ProjectCommandTransportResult(null, $"daemon returned HTTP {statusCode} for project command", false);
                }

                return new ProjectCommandTransportResult(null, $"daemon returned HTTP {statusCode}: {body}", false);
            }

            return new ProjectCommandTransportResult(body, null, false);
        }
        catch (OperationCanceledException)
        {
            var ping = await ProbeDaemonHealthAsync(uri);
            return new ProjectCommandTransportResult(
                null,
                $"daemon project command timed out after {(int)timeout.TotalSeconds}s (endpoint={uri}, daemonPing={ping}, hint=Unity main thread may be blocked or package resolution is stuck)",
                true);
        }
        catch (Exception ex)
        {
            return new ProjectCommandTransportResult(null, $"daemon project command request failed: {ex.Message}", false);
        }
    }

    private static async Task<string> ProbeDaemonHealthAsync(string requestUri)
    {
        try
        {
            if (!Uri.TryCreate(requestUri, UriKind.Absolute, out var uri))
            {
                return "unknown";
            }

            var pingUri = $"{uri.Scheme}://{uri.Host}:{uri.Port}/ping";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var response = await Http.GetAsync(pingUri, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return $"http-{(int)response.StatusCode}";
            }

            var body = (await response.Content.ReadAsStringAsync(cts.Token)).Trim();
            return body.Equals("PONG", StringComparison.OrdinalIgnoreCase) ? "ok" : $"unexpected:{body}";
        }
        catch (OperationCanceledException)
        {
            return "timeout";
        }
        catch (Exception ex)
        {
            return ex.GetType().Name;
        }
    }

    private static async Task<string?> ProbeDaemonRuntimeIdAsync(string requestUri)
    {
        try
        {
            if (!Uri.TryCreate(requestUri, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var runtimeUri = $"{uri.Scheme}://{uri.Host}:{uri.Port}/runtime-id";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var response = await Http.GetAsync(runtimeUri, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = (await response.Content.ReadAsStringAsync(cts.Token)).Trim();
            return string.IsNullOrWhiteSpace(body) ? null : body;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<ProjectCommandStatusDto?> ProbeProjectCommandStatusAsync(string requestUri, string requestId)
    {
        try
        {
            if (!Uri.TryCreate(requestUri, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var statusUri = $"{uri.Scheme}://{uri.Host}:{uri.Port}/project/command-status?requestId={Uri.EscapeDataString(requestId)}";
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var response = await Http.GetAsync(statusUri, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = (await response.Content.ReadAsStringAsync(cts.Token)).Trim();
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ProjectCommandStatusDto>(body, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private readonly record struct ProjectCommandTransportResult(
        string? Payload,
        string? Error,
        bool TimedOut);
}
