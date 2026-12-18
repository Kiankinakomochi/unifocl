using System.Diagnostics;

/// <summary>
/// Finds running Unity editors and Unity Hub instances.
/// </summary>
internal static class UnityProcessLocator
{
    // Linux editors rename their main thread, and the kernel reports that (cut to 15 characters) as the process name.
    private const string LINUX_EDITOR_PROCESS_NAME = "Unity Main Thre";

    public static bool IsEditorRunningForProject(string projectPath)
    {
        return AnyProcess(process =>
        {
            if (!IsEditorProcessName(process.ProcessName))
            {
                return false;
            }

            return !OperatingSystem.IsLinux()
                   || IsEditorCommandLineForProject(ReadLinuxCommandLine(process.Id), projectPath);
        });
    }

    public static bool IsAnyEditorOrHubRunning()
    {
        return AnyProcess(process =>
            IsEditorProcessName(process.ProcessName) || IsHubProcessName(process.ProcessName));
    }

    internal static bool IsEditorProcessName(string processName)
    {
        return processName.Equals("Unity", StringComparison.OrdinalIgnoreCase)
               || processName.Equals("Unity Editor", StringComparison.OrdinalIgnoreCase)
               || processName.StartsWith(LINUX_EDITOR_PROCESS_NAME, StringComparison.Ordinal);
    }

    internal static bool IsHubProcessName(string processName)
    {
        return processName.StartsWith("Unity Hub", StringComparison.OrdinalIgnoreCase)
               || processName.StartsWith("unityhub", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// An editor whose project cannot be read counts as a match: the caller already saw the
    /// project's lock file, and launching a second editor is the worse mistake.
    /// </summary>
    internal static bool IsEditorCommandLineForProject(IReadOnlyList<string> arguments, string projectPath)
    {
        for (var index = 0; index < arguments.Count - 1; index++)
        {
            if (arguments[index].Equals("-projectPath", StringComparison.OrdinalIgnoreCase))
            {
                var candidate = arguments[index + 1];
                return !Path.IsPathFullyQualified(candidate)
                       || NormalizePath(candidate).Equals(NormalizePath(projectPath), StringComparison.Ordinal);
            }
        }

        return true;
    }

    private static string NormalizePath(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static string[] ReadLinuxCommandLine(int pid)
    {
        try
        {
            return File.ReadAllText($"/proc/{pid}/cmdline").Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static bool AnyProcess(Func<Process, bool> predicate)
    {
        var found = false;
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    found = found || predicate(process);
                }
                catch (InvalidOperationException)
                {
                    // The process exited between being listed and being inspected.
                }
            }
        }

        return found;
    }
}
