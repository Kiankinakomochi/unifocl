/// <summary>Tells whether a running Editor has a project open, from the project's <c>Temp/UnityLockfile</c>.</summary>
internal static class UnityProjectLock
{
    /// <summary>
    /// Whether an Editor holds <paramref name="projectPath"/>'s lock right now. An Editor that crashed or
    /// was killed leaves the file behind, so the file alone says nothing.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">The lock file cannot be opened, so the answer is unknown.</exception>
    public static bool IsHeld(string projectPath)
    {
        try
        {
            using (File.Open(Path.Combine(projectPath, "Temp", "UnityLockfile"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
            }
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
        catch (IOException)
        {
            return true;
        }

        // .NET probes with flock, which on Linux does not see a lock taken with fcntl. There the
        // editor's command line names its project.
        return OperatingSystem.IsLinux() && UnityProcessLocator.IsEditorRunningForProject(projectPath);
    }
}
