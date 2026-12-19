using System.Text.Json;

/// <summary>
/// Parses and validates <c>/build scenes set &lt;json-array&gt;</c>. The array is read from the raw input because the
/// command tokenizer drops double quotes, which JSON needs.
/// </summary>
internal static class BuildScenesSetArguments
{
    public const string Usage =
        "usage: /build scenes set <json-array> [--dry-run]  (e.g. /build scenes set [\"Assets/Main.unity\",\"Assets/My Scenes/Level 1.unity\"])";

    private const string DryRunFlag = "--dry-run";

    public static bool TryParse(string input, out List<string> scenePaths, out bool dryRun, out string error)
    {
        scenePaths = [];
        dryRun = false;
        error = string.Empty;

        // spans: /build scenes set <json-array>
        var spans = CliCommandParsingService.TokenizeWithSpans(input);
        if (spans.Count < 4)
        {
            error = Usage;
            return false;
        }

        var json = StripDryRunFlag(input[(spans[2].Start + spans[2].Length)..].Trim(), out dryRun);
        if (json.Length >= 2 && json[0] == '\'' && json[^1] == '\'')
        {
            json = json[1..^1];
        }

        if (json.Length == 0)
        {
            error = Usage;
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                error = "invalid scene list: expected a JSON array of scene paths";
                return false;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.String)
                {
                    error = $"invalid scene entry {element.GetRawText()}: expected a scene path string";
                    return false;
                }

                var path = element.GetString()!.Replace('\\', '/');
                if (!seen.Add(path))
                {
                    error = $"invalid scene list: '{path}' is listed more than once";
                    return false;
                }

                scenePaths.Add(path);
            }
        }
        catch (JsonException ex)
        {
            error = $"invalid JSON array: {ex.Message}";
            return false;
        }

        if (scenePaths.Count == 0)
        {
            error = "invalid scene list: at least one scene path is required";
            return false;
        }

        return true;
    }

    public static bool TryValidateScenes(string projectPath, IReadOnlyList<string> scenePaths, out string error)
    {
        foreach (var path in scenePaths)
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)
                || path.Contains("..", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                error = $"invalid scene path '{path}': expected a .unity file under Assets";
                return false;
            }

            if (!File.Exists(Path.Combine(projectPath, path)))
            {
                error = $"scene file not found: {path}";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private static string StripDryRunFlag(string text, out bool dryRun)
    {
        dryRun = false;
        if (text.StartsWith(DryRunFlag + " ", StringComparison.OrdinalIgnoreCase))
        {
            dryRun = true;
            text = text[DryRunFlag.Length..].TrimStart();
        }

        if (text.EndsWith(" " + DryRunFlag, StringComparison.OrdinalIgnoreCase)
            || text.Equals(DryRunFlag, StringComparison.OrdinalIgnoreCase))
        {
            dryRun = true;
            text = text[..^DryRunFlag.Length].TrimEnd();
        }

        return text;
    }
}
