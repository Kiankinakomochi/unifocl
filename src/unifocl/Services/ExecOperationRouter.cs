using System.Text.Json;

/// <summary>
/// Routes structured ExecV2 requests through validation → approval → dispatch.
/// Delegates actual execution to ProjectDaemonBridge (existing infrastructure).
/// Test operations go to TestCommandService, which uses the attached Editor or the Unity CLI.
/// </summary>
internal sealed class ExecOperationRouter
{
    private readonly ExecCommandRegistry _registry;
    private readonly ExecApprovalService _approval;
    private readonly ExecSessionService _sessions;
    private readonly TestCommandService _testService;
    private readonly AssetDescribeService _assetDescribe;
    private readonly DebugArtifactService _debugArtifact;
    private readonly RuntimeTargetService _runtimeTarget;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ExecOperationRouter(ExecCommandRegistry registry, ExecApprovalService approval, ExecSessionService sessions)
    {
        _registry = registry;
        _approval = approval;
        _sessions = sessions;
        _testService = new TestCommandService();
        _assetDescribe = new AssetDescribeService();
        _debugArtifact = new DebugArtifactService();
        _runtimeTarget = new RuntimeTargetService(sessions);
    }

    /// <summary>Synchronous routing path used by the daemon HTTP endpoint.</summary>
    public ExecV2Response Route(ExecV2Request request, ProjectDaemonBridge projectBridge)
        => RouteAsync(request, projectBridge, CancellationToken.None).GetAwaiter().GetResult();

    public async Task<ExecV2Response> RouteAsync(ExecV2Request request, ProjectDaemonBridge projectBridge,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RequestId))
        {
            return Rejected("", "requestId is required");
        }

        // session.* operations are handled inline — no approval required
        if (request.Operation.StartsWith("session.", StringComparison.OrdinalIgnoreCase))
        {
            return HandleSessionOperation(request);
        }

        // approval.confirm is a special meta-operation that consumes a pending ticket
        if (request.Operation.Equals("approval.confirm", StringComparison.OrdinalIgnoreCase))
        {
            return await HandleConfirmAsync(request, projectBridge, cancellationToken).ConfigureAwait(false);
        }

        if (!_registry.IsKnown(request.Operation))
        {
            return Rejected(request.RequestId, $"unknown operation: {request.Operation}");
        }

        _registry.TryGetRisk(request.Operation, out var risk);
        var intent = request.Intent ?? new ExecV2Intent();

        // Touch session activity if provided
        if (!string.IsNullOrWhiteSpace(request.SessionId))
        {
            _sessions.Touch(request.SessionId);
        }

        // If an approval token is already supplied, validate and execute
        if (!string.IsNullOrWhiteSpace(intent.ApprovalToken))
        {
            return await ExecuteWithApprovalTokenAsync(request, intent, projectBridge, cancellationToken).ConfigureAwait(false);
        }

        // Gate destructive/privileged operations behind approval.
        // safe_write is allowed without approval when the session is trusted.
        var sessionTrusted = _sessions.IsTrusted(request.SessionId);
        if (_approval.IsApprovalRequired(risk, sessionTrusted))
        {
            var argsJson = request.Args.HasValue ? request.Args.Value.GetRawText() : null;
            var token = _approval.CreatePendingApproval(request.RequestId, request.Operation, argsJson);
            return new ExecV2Response(
                ExecV2Status.ApprovalRequired,
                request.RequestId,
                ApprovalToken: token,
                Message: $"operation '{request.Operation}' requires approval (risk: {risk}). " +
                         $"Re-submit with intent.approvalToken set to authorize execution.");
        }

        // runtime.* operations are dispatched via HTTP to the daemon's /runtime/* endpoints.
        if (request.Operation.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase))
        {
            return await _runtimeTarget.HandleAsync(request, cancellationToken).ConfigureAwait(false);
        }

        if (request.Operation.Equals("preview.run", StringComparison.OrdinalIgnoreCase))
        {
            return await HandlePreviewAsync(request, cancellationToken).ConfigureAwait(false);
        }

        // test.* operations can run without an attached Editor, so they are not dispatched through the daemon bridge.
        if (request.Operation.StartsWith("test.", StringComparison.OrdinalIgnoreCase))
        {
            return await DispatchTestOperationAsync(request, cancellationToken).ConfigureAwait(false);
        }

        // asset.describe is a composite command (daemon thumbnail export + local Python captioning).
        if (request.Operation.Equals("asset.describe", StringComparison.OrdinalIgnoreCase))
        {
            return await _assetDescribe.DescribeAsync(request, projectBridge, cancellationToken)
                .ConfigureAwait(false);
        }

        // validate.scripts runs dotnet build locally — no daemon required.
        if (request.Operation.Equals("validate.scripts", StringComparison.OrdinalIgnoreCase))
        {
            return DispatchScriptsValidation(request);
        }

        // debug-artifact operations are composite — orchestrate multiple sub-operations.
        if (request.Operation.Equals("debug-artifact.collect", StringComparison.OrdinalIgnoreCase))
        {
            return await DispatchDebugArtifactCollectAsync(request, projectBridge, cancellationToken)
                .ConfigureAwait(false);
        }

        if (request.Operation.Equals("debug-artifact.prep", StringComparison.OrdinalIgnoreCase))
        {
            return await DispatchDebugArtifactPrepAsync(request, cancellationToken)
                .ConfigureAwait(false);
        }

        // project.clone provisions an isolated copy of a Unity project — no daemon required.
        if (request.Operation.Equals("project.clone", StringComparison.OrdinalIgnoreCase))
        {
            return DispatchProjectClone(request);
        }

        return Dispatch(request, intent.DryRun, projectBridge);
    }

    private ExecV2Response HandleSessionOperation(ExecV2Request request)
    {
        switch (request.Operation.ToLowerInvariant())
        {
            case "session.open":
            {
                var projectPath = GetString(request.Args, "projectPath") ?? string.Empty;
                var runtimeType = GetString(request.Args, "runtimeType");
                var session = _sessions.Open(projectPath, runtimeType);
                return new ExecV2Response(
                    ExecV2Status.Completed,
                    request.RequestId,
                    Message: $"session opened",
                    Result: new { session.SessionId, session.ProjectPath, session.RuntimeType, session.Trusted });
            }

            case "session.close":
            {
                var targetId = GetString(request.Args, "sessionId") ?? request.SessionId ?? string.Empty;
                var closed = _sessions.Close(targetId);
                return new ExecV2Response(
                    ExecV2Status.Completed,
                    request.RequestId,
                    Message: closed ? "session closed" : "session not found");
            }

            case "session.status":
            {
                var targetId = GetString(request.Args, "sessionId") ?? request.SessionId ?? string.Empty;
                var session = _sessions.Get(targetId);
                if (session is null)
                {
                    return new ExecV2Response(ExecV2Status.Completed, request.RequestId, Message: "session not found");
                }

                return new ExecV2Response(
                    ExecV2Status.Completed,
                    request.RequestId,
                    Message: "session active",
                    Result: new
                    {
                        session.SessionId,
                        session.ProjectPath,
                        session.RuntimeType,
                        session.Trusted,
                        OpenedAtUtc = session.OpenedAtUtc.ToString("O"),
                        LastActivityUtc = session.LastActivityUtc.ToString("O")
                    });
            }

            default:
                return Rejected(request.RequestId, $"unknown session operation: {request.Operation}");
        }
    }

    private async Task<ExecV2Response> ExecuteWithApprovalTokenAsync(
        ExecV2Request request,
        ExecV2Intent intent,
        ProjectDaemonBridge projectBridge,
        CancellationToken cancellationToken = default)
    {
        if (!_approval.TryConsume(intent.ApprovalToken!, out var pending))
        {
            return Rejected(request.RequestId, "approval token is invalid or has already been consumed");
        }

        if (!pending!.Operation.Equals(request.Operation, StringComparison.OrdinalIgnoreCase))
        {
            return Rejected(
                request.RequestId,
                $"approval token was issued for operation '{pending.Operation}', not '{request.Operation}'");
        }

        // Runtime ops bypass the daemon bridge — route through RuntimeTargetService.
        if (request.Operation.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase))
        {
            return await _runtimeTarget.HandleAsync(request, cancellationToken).ConfigureAwait(false);
        }

        if (request.Operation.Equals("preview.run", StringComparison.OrdinalIgnoreCase))
        {
            return await HandlePreviewAsync(request, cancellationToken).ConfigureAwait(false);
        }

        return Dispatch(request, intent.DryRun, projectBridge);
    }

    private async Task<ExecV2Response> HandleConfirmAsync(
        ExecV2Request request, ProjectDaemonBridge projectBridge,
        CancellationToken cancellationToken = default)
    {
        var token = GetString(request.Args, "approvalToken");
        if (string.IsNullOrWhiteSpace(token))
        {
            return Rejected(request.RequestId, "approval.confirm requires args.approvalToken");
        }

        if (!_approval.TryConsume(token, out var pending))
        {
            return Rejected(request.RequestId, "approval token is invalid or expired");
        }

        // Reconstruct the original request from the stored pending approval
        JsonElement? originalArgs = null;
        if (pending!.ArgsJson is not null)
        {
            try
            {
                originalArgs = JsonSerializer.Deserialize<JsonElement>(pending.ArgsJson);
            }
            catch
            {
                originalArgs = null;
            }
        }

        var confirmedRequest = new ExecV2Request(
            pending.RequestId,
            request.SessionId,
            pending.Operation,
            originalArgs,
            new ExecV2Intent(DryRun: false, ApprovalToken: null));

        // Runtime ops bypass the daemon bridge.
        if (confirmedRequest.Operation.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase))
        {
            return await _runtimeTarget.HandleAsync(confirmedRequest, cancellationToken).ConfigureAwait(false);
        }

        if (confirmedRequest.Operation.Equals("preview.run", StringComparison.OrdinalIgnoreCase))
        {
            return await HandlePreviewAsync(confirmedRequest, cancellationToken).ConfigureAwait(false);
        }

        return Dispatch(confirmedRequest, dryRun: false, projectBridge);
    }

    private async Task<ExecV2Response> HandlePreviewAsync(ExecV2Request request, CancellationToken cancellationToken)
    {
        var session = _sessions.Get(request.SessionId);
        if (session is null || string.IsNullOrWhiteSpace(session.ProjectPath))
        {
            return Rejected(request.RequestId,
                "preview.run requires an active session with a projectPath. Open one with operation 'session.open'.");
        }

        var command = GetString(request.Args, "command");
        if (string.IsNullOrWhiteSpace(command))
        {
            return Rejected(request.RequestId, "preview.run requires args.command, as '<group> <name>' (e.g. 'gameobject create')");
        }

        System.Text.Json.Nodes.JsonObject? commandArgs = null;
        if (request.Args is { ValueKind: JsonValueKind.Object } args
            && args.TryGetProperty("args", out var argsElement)
            && argsElement.ValueKind == JsonValueKind.Object)
        {
            commandArgs = System.Text.Json.Nodes.JsonNode.Parse(argsElement.GetRawText()) as System.Text.Json.Nodes.JsonObject;
        }

        var ttl = 300;
        if (request.Args is { ValueKind: JsonValueKind.Object } ttlArgs
            && ttlArgs.TryGetProperty("ttl", out var ttlElement)
            && ttlElement.TryGetInt32(out var ttlValue))
        {
            ttl = ttlValue;
        }

        var outcome = await PipelinePreviewService.RunAsync(session.ProjectPath, command, commandArgs, ttl, cancellationToken)
            .ConfigureAwait(false);
        return new ExecV2Response(
            outcome.Ok ? ExecV2Status.Completed : ExecV2Status.Failed,
            request.RequestId,
            Message: string.Join("\n", PipelinePreviewService.Describe(outcome)),
            Result: new
            {
                command = outcome.Command,
                commandOk = outcome.CommandOk,
                commandResult = outcome.CommandResult,
                commandError = outcome.CommandError,
                reverted = outcome.Reverted,
                report = outcome.Report,
                error = outcome.Error,
            });
    }

    private ExecV2Response Dispatch(ExecV2Request request, bool dryRun, ProjectDaemonBridge projectBridge)
    {
        if (!_registry.TryBuildProjectRequest(request, dryRun, out var dto, out var validationError))
        {
            return Rejected(request.RequestId, validationError ?? "failed to build project request");
        }

        var serialized = JsonSerializer.Serialize(dto, JsonOptions);
        if (!projectBridge.TryHandle($"PROJECT_CMD {serialized}", out var response))
        {
            return new ExecV2Response(
                ExecV2Status.Failed,
                request.RequestId,
                Message: "project bridge did not handle the operation");
        }

        ProjectCommandResponseDto? result = null;
        try
        {
            result = JsonSerializer.Deserialize<ProjectCommandResponseDto>(response, JsonOptions);
        }
        catch
        {
            // leave result null; treat as failure
        }

        var status = result?.Ok == true ? ExecV2Status.Completed : ExecV2Status.Failed;
        return new ExecV2Response(status, request.RequestId, Message: result?.Message, Result: result);
    }

    /// <summary>
    /// Dispatches test.* operations to TestCommandService.
    /// Requires a session with a valid projectPath.
    /// </summary>
    private async Task<ExecV2Response> DispatchTestOperationAsync(
        ExecV2Request request,
        CancellationToken cancellationToken)
    {
        var session = _sessions.Get(request.SessionId);
        if (session is null || string.IsNullOrWhiteSpace(session.ProjectPath))
        {
            return Rejected(request.RequestId,
                "test operations require an active session with a projectPath. " +
                "Open a session first with operation 'session.open'.");
        }

        var projectPath = session.ProjectPath;

        switch (request.Operation.ToLowerInvariant())
        {
            case "test.list":
            {
                var (ok, result, error) = await _testService.ExecListAsync(projectPath, cancellationToken)
                    .ConfigureAwait(false);
                return ok
                    ? new ExecV2Response(ExecV2Status.Completed, request.RequestId, Result: result)
                    : new ExecV2Response(ExecV2Status.Failed, request.RequestId, Message: error);
            }

            case "test.run":
            {
                var platformRaw = GetString(request.Args, "platform") ?? "editmode";
                var timeoutSecs = request.Args.HasValue
                    && request.Args.Value.TryGetProperty("timeoutSeconds", out var tsProp)
                    && tsProp.ValueKind == JsonValueKind.Number
                    ? tsProp.GetInt32()
                    : 0;

                var platform = platformRaw.Equals("playmode", StringComparison.OrdinalIgnoreCase)
                    ? TestPlatform.PlayMode
                    : TestPlatform.EditMode;

                var timeout = timeoutSecs > 0
                    ? TimeSpan.FromSeconds(timeoutSecs)
                    : platform == TestPlatform.PlayMode
                        ? TimeSpan.FromMinutes(30)
                        : TimeSpan.FromMinutes(10);

                var (ok, result, error) = await _testService.ExecRunAsync(
                    projectPath, platform, timeout, cancellationToken).ConfigureAwait(false);
                return ok
                    ? new ExecV2Response(ExecV2Status.Completed, request.RequestId, Result: result)
                    : new ExecV2Response(ExecV2Status.Failed, request.RequestId, Message: error);
            }

            case "test.flaky-report":
            {
                var (ok, result, error) = _testService.ExecFlakyReportAsync(projectPath);
                return ok
                    ? new ExecV2Response(ExecV2Status.Completed, request.RequestId, Result: result)
                    : new ExecV2Response(ExecV2Status.Failed, request.RequestId, Message: error);
            }

            default:
                return Rejected(request.RequestId, $"unknown test operation: {request.Operation}");
        }
    }

    /// <summary>
    /// Dispatches validate.scripts by running the offline Roslyn compile check.
    /// </summary>
    private ExecV2Response DispatchScriptsValidation(ExecV2Request request)
    {
        var session = _sessions.Get(request.SessionId);
        if (session is null || string.IsNullOrWhiteSpace(session.ProjectPath))
        {
            return Rejected(request.RequestId,
                "validate.scripts requires an active session with a projectPath. " +
                "Open a session first with operation 'session.open'.");
        }

        var (ok, result, error) = ValidateCommandService.ExecScriptsValidation(session.ProjectPath);
        return ok
            ? new ExecV2Response(ExecV2Status.Completed, request.RequestId, Result: result)
            : new ExecV2Response(ExecV2Status.Failed, request.RequestId, Message: error);
    }

    /// <summary>
    /// Dispatches debug-artifact.collect by orchestrating multiple sub-operations
    /// and persisting the assembled artifact to disk.
    /// </summary>
    private async Task<ExecV2Response> DispatchDebugArtifactCollectAsync(
        ExecV2Request request,
        ProjectDaemonBridge projectBridge,
        CancellationToken ct)
    {
        var tier = 1;
        if (request.Args.HasValue
            && request.Args.Value.TryGetProperty("tier", out var tierProp)
            && tierProp.ValueKind == JsonValueKind.Number)
        {
            tier = Math.Clamp(tierProp.GetInt32(), 0, 3);
        }

        DebugArtifactTicketMeta? ticketMeta = null;
        if (request.Args.HasValue
            && request.Args.Value.TryGetProperty("ticketMeta", out var tmProp)
            && tmProp.ValueKind == JsonValueKind.Object)
        {
            ticketMeta = JsonSerializer.Deserialize<DebugArtifactTicketMeta>(tmProp.GetRawText(), JsonOptions);
        }

        var session = _sessions.Get(request.SessionId);
        var projectPath = session?.ProjectPath ?? Environment.CurrentDirectory;
        var daemonPort = DebugArtifactService.ResolveDaemonPort(projectPath);

        var artifact = await _debugArtifact.CollectAsync(tier, daemonPort, ticketMeta, ct);
        var outputPath = _debugArtifact.PersistArtifact(artifact, projectPath);

        return new ExecV2Response(
            ExecV2Status.Completed,
            request.RequestId,
            Message: $"debug artifact collected (tier {tier}) → {outputPath}",
            Result: new { outputPath, artifact });
    }

    private async Task<ExecV2Response> DispatchDebugArtifactPrepAsync(
        ExecV2Request request,
        CancellationToken ct)
    {
        var tier = 1;
        if (request.Args.HasValue
            && request.Args.Value.TryGetProperty("tier", out var tierProp)
            && tierProp.ValueKind == JsonValueKind.Number)
        {
            tier = Math.Clamp(tierProp.GetInt32(), 0, 3);
        }

        var session = _sessions.Get(request.SessionId);
        var projectPath = session?.ProjectPath ?? Environment.CurrentDirectory;
        var daemonPort = DebugArtifactService.ResolveDaemonPort(projectPath);

        var result = await _debugArtifact.PrepAsync(tier, daemonPort, ct);

        return new ExecV2Response(
            result.Ok ? ExecV2Status.Completed : ExecV2Status.Failed,
            request.RequestId,
            Message: result.Ok
                ? $"prep complete (tier {tier}). {result.NextStep}"
                : $"prep partially failed (tier {tier}). {result.NextStep}",
            Result: result);
    }

    private static ExecV2Response Rejected(string requestId, string message)
        => new(ExecV2Status.Rejected, requestId, Message: message);

    private static ExecV2Response DispatchProjectClone(ExecV2Request request)
    {
        var sourcePath  = GetString(request.Args, "sourcePath");
        var destPath    = GetString(request.Args, "destPath");
        var seedLibrary = GetBool(request.Args, "seedLibrary", defaultValue: true);

        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            return Rejected(request.RequestId, "project.clone: args.sourcePath is required");
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            return Rejected(request.RequestId, "project.clone: args.destPath is required");
        }

        var result = ProjectCloneService.Clone(sourcePath, destPath, seedLibrary);

        if (!result.Ok)
        {
            return new ExecV2Response(ExecV2Status.Failed, request.RequestId, Message: result.Message);
        }

        return new ExecV2Response(
            ExecV2Status.Completed,
            request.RequestId,
            Message: result.Message,
            Result: new
            {
                clonedPath       = result.ClonedPath,
                libraryCopied    = result.LibraryCopied,
                totalBytesCopied = result.TotalBytesCopied,
                hint             = $"open the isolated project with: /open {result.ClonedPath}"
            });
    }

    private static string? GetString(JsonElement? element, string key)
    {
        if (element is null || element.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return element.Value.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static bool GetBool(JsonElement? element, string key, bool defaultValue = false)
    {
        if (element is null || element.Value.ValueKind != JsonValueKind.Object)
        {
            return defaultValue;
        }

        if (!element.Value.TryGetProperty(key, out var prop))
        {
            return defaultValue;
        }

        return prop.ValueKind switch
        {
            JsonValueKind.True  => true,
            JsonValueKind.False => false,
            _                   => defaultValue
        };
    }
}
