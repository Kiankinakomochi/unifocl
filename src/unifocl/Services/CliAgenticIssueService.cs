using System.Text.RegularExpressions;

internal static class CliAgenticIssueService
{
    // Commands mark a success line with a leading [green], and print text they only pass on (test names,
    // eval results, response JSON) in [white] or the muted color. Words in those lines are not a verdict.
    private static readonly Regex NonIssueStyleRegex = new(@"^\s*\[(green|white)\]", RegexOptions.Compiled);

    public static (List<AgenticError> Errors, List<AgenticWarning> Warnings, bool RequiresEscalation, string? EscalationEvidence) ParseAgenticIssuesFromLogs(List<string> streamLog)
    {
        var errors = new List<AgenticError>();
        var warnings = new List<AgenticWarning>();
        string? escalationEvidence = null;
        foreach (var raw in streamLog)
        {
            var line = AgenticFormatter.StripMarkup(raw);
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (NonIssueStyleRegex.IsMatch(raw)
                || raw.StartsWith($"[{CliTheme.TextMuted}]", StringComparison.Ordinal))
            {
                continue;
            }

            var lower = line.ToLowerInvariant();
            if (IsBenignUnityLicensingLine(lower))
            {
                warnings.Add(new AgenticWarning("W_UNITY_LICENSING", line));
                continue;
            }

            if (IsRecoverableUnityCompileBootstrapLine(lower))
            {
                warnings.Add(new AgenticWarning("W_UNITY_COMPILE_RECOVERABLE", line));
                continue;
            }

            if (LooksLikeEscalationRequired(lower) && string.IsNullOrWhiteSpace(escalationEvidence))
            {
                escalationEvidence = line;
            }

            if (lower.StartsWith("error") || ContainsFailureWord(lower) || lower.StartsWith("x "))
            {
                var code = GuessErrorCode(lower);
                if (code == "E_UNITY_API" && lower.Contains("being used by another process"))
                {
                    code = "E_PROJECT_LOCKED";
                    errors.Add(new AgenticError(code, line, "concurrent agents must clone the project to an isolated worktree; use agent-worktree.sh provision --seed-library"));
                    continue;
                }
                errors.Add(new AgenticError(code, line));
                continue;
            }

            if (lower.StartsWith("warning") || lower.StartsWith("note") || lower.Contains("yellow"))
            {
                warnings.Add(new AgenticWarning("W_GENERIC", line));
            }
        }

        var requiresEscalation = !string.IsNullOrWhiteSpace(escalationEvidence) && errors.Count > 0;
        if (requiresEscalation && !errors.Any(error => error.Code.Equals("E_ESCALATION_REQUIRED", StringComparison.Ordinal)))
        {
            errors.Add(new AgenticError(
                "E_ESCALATION_REQUIRED",
                $"execution likely blocked by sandbox/network restrictions ({escalationEvidence})",
                "rerun the same command with elevated permissions (sandbox_permissions=require_escalated)"));
        }

        return (errors, warnings, requiresEscalation, escalationEvidence);
    }

    /// <summary>
    /// Matches "failed" as a whole word rather than as a fragment of an identifier.
    /// </summary>
    /// <remarks>
    /// This classifier runs over the log stream of every agentic exec, and <c>test list</c> prints
    /// one line per test case using the fully-qualified test name. Both boundaries must be checked:
    /// a trailing-only fragment such as <c>Purchase_GrantFailure_ReturnsGrantFailed</c> is caught by
    /// the left check, while a leading one such as <c>Foo.FailedStateTests.Handles_Retry</c> is only
    /// caught by the right. Real failure messages ("failed to write", "compile: failed") keep a
    /// separator on both sides and still match.
    /// </remarks>
    internal static bool ContainsFailureWord(string normalizedLine) => ContainsWord(normalizedLine, "failed");

    private static bool ContainsWord(string normalizedLine, string token)
    {
        for (var index = normalizedLine.IndexOf(token, StringComparison.Ordinal);
             index >= 0;
             index = normalizedLine.IndexOf(token, index + 1, StringComparison.Ordinal))
        {
            var startsWord = index == 0 || !IsWordCharacter(normalizedLine[index - 1]);

            var afterToken = index + token.Length;
            var endsWord = afterToken >= normalizedLine.Length || !IsWordCharacter(normalizedLine[afterToken]);

            if (startsWord && endsWord)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWordCharacter(char value) => char.IsLetterOrDigit(value) || value == '_';

    private static bool IsBenignUnityLicensingLine(string normalizedLine)
    {
        return normalizedLine.Contains("licensingclient has failed validation; ignoring")
               || normalizedLine.Contains("access token is unavailable; failed to update");
    }

    private static bool IsRecoverableUnityCompileBootstrapLine(string normalizedLine)
    {
        return normalizedLine.Contains("unity:")
               && IsRecoverableBuildFailureLine(normalizedLine);
    }

    /// <summary>
    /// Recoverable build-bootstrap failure marker shared with daemon startup classification
    /// (<c>DaemonControlService</c>), so one-shot agentic parsing and daemon startup diagnostics
    /// agree on which build failures are transient rather than compile errors.
    /// </summary>
    internal static bool IsRecoverableBuildFailureLine(string line)
    {
        return line.Contains("Tundra build failed", StringComparison.OrdinalIgnoreCase);
    }

    public static int ResolveExitCode(List<AgenticError> errors)
    {
        if (errors.Count == 0)
        {
            return 0;
        }

        if (errors.Any(error => error.Code is "E_ESCALATION_REQUIRED"))
        {
            return 6;
        }

        if (errors.Any(error => error.Code is "E_PROJECT_LOCKED"))
        {
            return 5;
        }

        if (errors.Any(error => error.Code is "E_PARSE" or "E_VALIDATION" or "E_MODE_INVALID" or "E_NOT_FOUND" or "E_VCS_SETUP_REQUIRED"))
        {
            return 2;
        }

        if (errors.Any(error => error.Code is "E_TIMEOUT" or "E_UNITY_API"))
        {
            return 3;
        }

        return 4;
    }

    private static bool LooksLikeEscalationRequired(string normalizedLine)
    {
        return normalizedLine.Contains("operation not permitted")
               || normalizedLine.Contains("permission denied")
               || normalizedLine.Contains("access to the path")
               || normalizedLine.Contains("listen eperm")
               || normalizedLine.Contains("sandboxdenied")
               || normalizedLine.Contains("could not lock config file")
               || normalizedLine.Contains("could not resolve host")
               || normalizedLine.Contains("nodename nor servname provided")
               || normalizedLine.Contains("name or service not known")
               || normalizedLine.Contains("temporary failure in name resolution")
               || normalizedLine.Contains("network is unreachable")
               || normalizedLine.Contains("failed to connect to")
               || normalizedLine.Contains("service index for source https://api.nuget.org");
    }

    private static string GuessErrorCode(string normalizedLine)
    {
        if (normalizedLine.Contains("another process is already opening")
            || normalizedLine.Contains("another unity instance")
            || normalizedLine.Contains("concurrent agents must clone"))
        {
            return "E_PROJECT_LOCKED";
        }

        if (normalizedLine.Contains("usage") || normalizedLine.Contains("invalid"))
        {
            return "E_PARSE";
        }

        if (normalizedLine.Contains("vcs setup", StringComparison.OrdinalIgnoreCase))
        {
            return "E_VCS_SETUP_REQUIRED";
        }

        if (normalizedLine.Contains("open a project first") || ContainsWord(normalizedLine, "mode"))
        {
            // Whole word: "Bridge mode" is a context error, "EditMode" and "PlayMode" are test platforms.
            return "E_MODE_INVALID";
        }

        if (normalizedLine.Contains("not found"))
        {
            return "E_NOT_FOUND";
        }

        if (normalizedLine.Contains("timeout") || normalizedLine.Contains("unreachable"))
        {
            return "E_TIMEOUT";
        }

        if (normalizedLine.Contains("daemon"))
        {
            return "E_UNITY_API";
        }

        return "E_VALIDATION";
    }
}
