using Spectre.Console;

internal sealed partial class ProjectViewService
{
    private static readonly TimeSpan TrackableProgressRenderInterval = TimeSpan.FromMilliseconds(250);
    private readonly ProjectViewRenderer _renderer = new();
    private readonly HierarchyDaemonClient _daemonClient = new();
    private Action<string>? _projectLog;

    private enum ProjectFocusTabResult
    {
        ExpandedDirectory,
        NestedDirectory,
        OpenedAsset
    }

    public void OpenInitialView(CliSessionState session)
    {
        if (string.IsNullOrWhiteSpace(session.CurrentProjectPath))
        {
            return;
        }

        ProjectViewTreeUtils.ResetToAssetsRoot(session.ProjectView, session.CurrentProjectPath);
        RenderFrame(session.ProjectView);
    }

    public async Task<bool> TryHandleProjectViewCommandAsync(
        string input,
        CliSessionState session,
        DaemonControlService daemonControlService,
        DaemonRuntime daemonRuntime,
        Action<string>? log = null)
    {
        _projectLog = log;
        if (string.IsNullOrWhiteSpace(session.CurrentProjectPath))
        {
            return false;
        }

        ProjectViewTreeUtils.InitializeIfNeeded(session.ProjectView, session.CurrentProjectPath);
        var tokens = ProjectViewServiceUtils.Tokenize(input);
        CliDryRunDiffService.TryStripDryRunFlag(tokens, out var dryRunRequested);
        using var dryRunScope = CliDryRunScope.Push(dryRunRequested);
        if (tokens.Count == 0)
        {
            await SyncAssetIndexAsync(session);
            RenderFrame(session.ProjectView);
            return true;
        }

        var outputs = new List<string>();
        var handled = false;
        session.ProjectView.ExpandTranscriptForUpmList = false;

        if (tokens.Count >= 3
            && tokens[0].Equals("cd", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(tokens[1], out var index)
            && tokens[2].Equals("-long", StringComparison.OrdinalIgnoreCase))
        {
            handled = ProjectViewTreeUtils.HandleExpand(index, session.ProjectView, outputs);
        }
        else if (tokens.Count >= 2
                 && tokens[0].Equals("cd", StringComparison.OrdinalIgnoreCase)
                 && int.TryParse(tokens[1], out index))
        {
            handled = ProjectViewTreeUtils.HandleNest(index, session.ProjectView, outputs);
        }
        else if (tokens.Count >= 2
                 && (tokens[0].Equals("mk", StringComparison.OrdinalIgnoreCase)
                     || tokens[0].Equals("make", StringComparison.OrdinalIgnoreCase)))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleMkViaBridgeAsync(tokens, session, outputs);
        }
        else if (tokens.Count >= 2 && tokens[0].Equals("load", StringComparison.OrdinalIgnoreCase))
        {
            var selector = string.Join(' ', tokens.Skip(1));
            handled = await HandleLoadViaBridgeAsync(selector, session, outputs, daemonControlService, daemonRuntime);
        }
        else if (tokens.Count >= 3 && tokens[0].Equals("rename", StringComparison.OrdinalIgnoreCase) && int.TryParse(tokens[1], out index))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleRenameViaBridgeAsync(index, tokens[2], session, outputs);
        }
        else if (tokens.Count >= 2 && tokens[0].Equals("rm", StringComparison.OrdinalIgnoreCase))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleRemoveViaBridgeAsync(tokens[1], session, outputs);
        }
        else if (tokens[0].Equals("up", StringComparison.OrdinalIgnoreCase))
        {
            handled = ProjectViewTreeUtils.HandleUp(session.ProjectView, outputs);
        }
        else if (tokens[0].Equals("ls", StringComparison.OrdinalIgnoreCase)
                 || tokens[0].Equals("ref", StringComparison.OrdinalIgnoreCase))
        {
            ProjectViewTreeUtils.RefreshTree(session.CurrentProjectPath, session.ProjectView);
            await SyncAssetIndexAsync(session);
            outputs.Add("[i] refreshed project tree");
            handled = true;
        }
        else if (tokens[0].Equals("f", StringComparison.OrdinalIgnoreCase)
                 || tokens[0].Equals("ff", StringComparison.OrdinalIgnoreCase))
        {
            handled = await HandleFuzzyFindAsync(session, tokens, outputs);
        }
        else if (tokens[0].Equals("asset", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Count < 2)
            {
                outputs.Add("[x] usage: asset <find|duplicate|create-script|get|set|refresh|rename|remove> <...>");
                handled = true;
            }
            else if (tokens[1].Equals("find", StringComparison.OrdinalIgnoreCase))
            {
                var findTokens = tokens.Count >= 3
                    ? new List<string> { "f", string.Join(' ', tokens.Skip(2)) }
                    : new List<string> { "f" };
                handled = await HandleFuzzyFindAsync(session, findTokens, outputs);
            }
            else if (tokens[1].Equals("duplicate", StringComparison.OrdinalIgnoreCase))
            {
                if (!EnsureVcsSetupForMutation(session, outputs))
                {
                    handled = true;
                    ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                    RenderFrame(session.ProjectView);
                    return true;
                }

                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleDuplicateAssetViaBridgeAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("get", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleAssetGetAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("set", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleAssetSetAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("refresh", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleAssetRefreshAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("rename", StringComparison.OrdinalIgnoreCase))
            {
                if (!EnsureVcsSetupForMutation(session, outputs))
                {
                    handled = true;
                    ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                    RenderFrame(session.ProjectView);
                    return true;
                }

                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleAssetRenameByPathAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("remove", StringComparison.OrdinalIgnoreCase))
            {
                if (!EnsureVcsSetupForMutation(session, outputs))
                {
                    handled = true;
                    ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                    RenderFrame(session.ProjectView);
                    return true;
                }

                await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
                handled = await HandleAssetRemoveByPathAsync(tokens, session, outputs);
            }
            else if (tokens[1].Equals("create-script", StringComparison.OrdinalIgnoreCase))
            {
                handled = await HandleAssetCreateScriptAsync(
                    tokens, session, outputs, daemonControlService, daemonRuntime);
            }
            else
            {
                outputs.Add("[x] usage: asset <find|duplicate|create-script|get|set|refresh|rename|remove> <...>");
                handled = true;
            }
        }
        else if (tokens[0].Equals("upm", StringComparison.OrdinalIgnoreCase))
        {
            handled = await HandleUpmCommandAsync(session, tokens, outputs, daemonControlService, daemonRuntime);
        }
        else if (tokens[0].Equals("addressable", StringComparison.OrdinalIgnoreCase))
        {
            if (IsAddressableMutationCommand(tokens) && !EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleAddressableCommandAsync(session, tokens, outputs, daemonControlService, daemonRuntime);
        }
        else if (tokens[0].Equals("prefab", StringComparison.OrdinalIgnoreCase))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandlePrefabCommandAsync(session, tokens, outputs, daemonControlService, daemonRuntime);
        }
        else if (tokens[0].Equals("animator", StringComparison.OrdinalIgnoreCase))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleAnimatorCommandAsync(session, tokens, outputs);
        }
        else if (tokens[0].Equals("clip", StringComparison.OrdinalIgnoreCase))
        {
            if (!EnsureVcsSetupForMutation(session, outputs))
            {
                handled = true;
                ProjectViewTranscriptUtils.Append(session.ProjectView, outputs);
                RenderFrame(session.ProjectView);
                return true;
            }

            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleClipCommandAsync(session, tokens, outputs);
        }
        else if (tokens[0].Equals("runtime", StringComparison.OrdinalIgnoreCase))
        {
            await EnsureModeContextAsync(session, daemonControlService, daemonRuntime);
            handled = await HandleRuntimeCommandAsync(tokens, session, outputs);
        }
        else if (tokens.Count >= 2
                 && tokens[0].Equals("project", StringComparison.OrdinalIgnoreCase)
                 && tokens[1].Equals("clone", StringComparison.OrdinalIgnoreCase))
        {
            // project clone does not need a running daemon — pure filesystem operation
            handled = HandleProjectCloneCommand(tokens, outputs);
        }

        if (!handled)
        {
            return false;
        }

        EmitOutputs(session.ProjectView, outputs);
        RenderFrame(session.ProjectView);
        return true;
    }

    private static bool EnsureVcsSetupForMutation(CliSessionState session, List<string> outputs)
    {
        if (string.IsNullOrWhiteSpace(session.CurrentProjectPath))
        {
            return true;
        }

        var guard = ProjectVcsProfileService.EnsureInteractiveMutationReady(session.CurrentProjectPath, session);
        if (guard.Allowed)
        {
            if (!string.IsNullOrWhiteSpace(guard.Message))
            {
                outputs.Add($"[i] {guard.Message}");
            }

            return true;
        }

        // "error:" survives markup stripping, so one-shot callers get a nonzero exit code.
        outputs.Add($"[red]error[/]: {guard.Message}");
        return false;
    }

    private async Task<ProjectCommandResponseDto> ExecuteProjectCommandAsync(
        CliSessionState session,
        ProjectCommandRequestDto request,
        Action<string>? onStatus = null)
    {
        if (DaemonControlService.GetPort(session) is not int port)
        {
            return new ProjectCommandResponseDto(false, "daemon is not attached", null, null);
        }

        return await _daemonClient.ExecuteProjectCommandAsync(port, request, onStatus);
    }

    private static bool TryAppendDryRunDiff(List<string> outputs, string? content)
    {
        if (!CliDryRunDiffService.TryCaptureDiffFromContent(content, out var diff) || diff is null)
        {
            return false;
        }

        CliDryRunDiffService.AppendUnifiedDiffToLog(outputs, diff);
        return true;
    }

    private async Task<bool> HandleFuzzyFindAsync(CliSessionState session, IReadOnlyList<string> tokens, List<string> outputs)
    {
        if (tokens.Count < 2)
        {
            outputs.Add("[x] usage: f [--type <type>|t:<type>] <query>");
            return true;
        }

        await SyncAssetIndexAsync(session);
        var state = session.ProjectView;
        if (state.AssetPathByInstanceId.Count == 0)
        {
            outputs.Add("[x] asset index is empty; refresh with ls");
            return true;
        }

        var query = string.Join(' ', tokens.Skip(1));
        var (typeFilter, term) = ProjectViewServiceUtils.ParseProjectQuery(query);
        var matches = new List<ProjectFuzzyMatch>();

        foreach (var entry in state.AssetPathByInstanceId)
        {
            if (!ProjectViewServiceUtils.PassesTypeFilter(entry.Value, typeFilter))
            {
                continue;
            }

            var score = 1d;
            var matched = string.IsNullOrWhiteSpace(term)
                || FuzzyMatcher.TryScore(term, entry.Value, out score);
            if (!matched)
            {
                continue;
            }

            matches.Add(new ProjectFuzzyMatch(0, entry.Key, entry.Value, score));
        }

        var top = matches
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Path, StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .Select((match, index) => match with { Index = index })
            .ToList();
        state.LastFuzzyMatches.Clear();
        state.LastFuzzyMatches.AddRange(top);

        if (top.Count == 0)
        {
            outputs.Add($"[x] no fuzzy results for: {query}");
            return true;
        }

        outputs.Add($"[*] fuzzy results for: {query}");
        foreach (var match in top)
        {
            outputs.Add($"[{match.Index}] {match.Path}");
        }

        return true;
    }

    private async Task<T> RunTrackableProgressAsync<T>(
        CliSessionState session,
        string activity,
        TimeSpan expectedDuration,
        Func<Task<T>> operation)
    {
        _ = expectedDuration;
        var startedAt = DateTime.UtcNow;
        _projectLog?.Invoke($"[grey]progress[/]: {Markup.Escape(activity)}...");
        try
        {
            var result = await operation();
            var total = DateTime.UtcNow - startedAt;
            _projectLog?.Invoke($"[grey]progress[/]: {Markup.Escape(activity)} done ({total.TotalSeconds:0.0}s)");
            return result;
        }
        catch
        {
            var total = DateTime.UtcNow - startedAt;
            _projectLog?.Invoke($"[red]progress[/]: {Markup.Escape(activity)} failed ({total.TotalSeconds:0.0}s)");
            throw;
        }
    }

    private void RenderFrame(ProjectViewState state, int? highlightedEntryIndex = null, bool focusModeEnabled = false)
    {
        if (CliRuntimeState.SuppressConsoleOutput)
        {
            return;
        }

        if (!Console.IsOutputRedirected)
        {
            Console.Write("\u001b[H\u001b[0J");
        }

        var lines = _renderer.Render(state, highlightedEntryIndex, focusModeEnabled);
        foreach (var line in lines)
        {
            CliTheme.MarkupLine(line);
        }
    }

    private void EmitOutputs(ProjectViewState state, IReadOnlyList<string> outputs)
    {
        if (outputs.Count == 0)
        {
            return;
        }

        if (_projectLog is null)
        {
            ProjectViewTranscriptUtils.Append(state, outputs);
            return;
        }

        foreach (var output in outputs)
        {
            _projectLog(output);
        }
    }

    private static async Task<bool> EnsureModeContextAsync(
        CliSessionState session,
        DaemonControlService daemonControlService,
        DaemonRuntime daemonRuntime,
        bool requireBridgeMode = false)
    {
        if (await daemonControlService.TouchAttachedDaemonAsync(session))
        {
            if (!requireBridgeMode)
            {
                return true;
            }
        }

        if (string.IsNullOrWhiteSpace(session.CurrentProjectPath))
        {
            return false;
        }

        if (!requireBridgeMode
            && DaemonControlService.IsUnityClientActiveForProject(session.CurrentProjectPath))
        {
            await daemonControlService.TryAttachProjectDaemonAsync(session.CurrentProjectPath, session);
            return true;
        }

        return await daemonControlService.EnsureProjectDaemonAsync(
            session.CurrentProjectPath,
            daemonRuntime,
            session,
            _ => { },
            requireBridgeMode);
    }

    private async Task SyncAssetIndexAsync(CliSessionState session)
    {
        if (DaemonControlService.GetPort(session) is not int port)
        {
            return;
        }

        var state = session.ProjectView;
        var sync = await _daemonClient.SyncAssetIndexAsync(port, state.AssetIndexRevision);
        if (sync is null || sync.Unchanged)
        {
            return;
        }

        state.AssetIndexRevision = sync.Revision;
        state.AssetPathByInstanceId.Clear();
        foreach (var entry in sync.Entries)
        {
            state.AssetPathByInstanceId[entry.InstanceId] = entry.Path;
        }
    }

    public async Task SyncMkTypeCacheAsync(CliSessionState session)
    {
        if (DaemonControlService.GetPort(session) is not int port)
        {
            return;
        }

        try
        {
            var response = await _daemonClient.ExecuteProjectCommandAsync(
                port,
                new ProjectCommandRequestDto("query-mk-types", null, null, null));
            if (!response.Ok || string.IsNullOrWhiteSpace(response.Content))
            {
                return;
            }

            var payload = System.Text.Json.JsonSerializer.Deserialize<QueryMkTypesPayload>(
                response.Content,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (payload?.Types is null || payload.Types.Count == 0)
            {
                return;
            }

            var state = session.ProjectView;
            state.CachedMkTypes.Clear();
            state.CachedMkTypes.AddRange(payload.Types);
        }
        catch
        {
            // Non-critical — intellisense falls back to static catalog
        }
    }

    public async Task SyncComponentTypeCacheAsync(CliSessionState session)
    {
        if (DaemonControlService.GetPort(session) is not int port)
        {
            return;
        }

        try
        {
            var response = await _daemonClient.ExecuteProjectCommandAsync(
                port,
                new ProjectCommandRequestDto("query-component-types", null, null, null));
            if (!response.Ok || string.IsNullOrWhiteSpace(response.Content))
            {
                return;
            }

            var payload = System.Text.Json.JsonSerializer.Deserialize<QueryMkTypesPayload>(
                response.Content,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (payload?.Types is null || payload.Types.Count == 0)
            {
                return;
            }

            var state = session.ProjectView;
            state.CachedComponentTypes.Clear();
            state.CachedComponentTypes.AddRange(payload.Types);
        }
        catch
        {
            // Non-critical — intellisense falls back to static catalog
        }
    }

    private sealed record QueryMkTypesPayload(List<string> Types);
}
