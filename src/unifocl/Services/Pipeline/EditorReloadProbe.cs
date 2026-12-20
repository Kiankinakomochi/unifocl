/// <summary>Where a project's Editor stands when a Pipeline call did not get through.</summary>
internal enum EditorLinkState
{
    /// <summary>No Editor that served commands has the project open.</summary>
    Gone,

    /// <summary>The Editor is alive and its server is down, as in a script reload.</summary>
    Reloading,

    /// <summary>The Editor is alive and its server is up, or was until a moment ago.</summary>
    Serving,
}

/// <summary>
/// Tells an Editor that reloads scripts from one that is gone, after a Pipeline call found no server.
/// </summary>
/// <remarks>
/// The com.unity.pipeline package stops its server and deletes its descriptor before an assembly reload,
/// so the Unity CLI sees the same thing in both cases. Unity 6 writes neither <c>Temp/compiling.lock</c>
/// nor <c>Temp/domainreload.lock</c>. What does hold, in GUI and batchmode Editors alike, is:
/// <list type="bullet">
/// <item>The Editor keeps <c>Temp/UnityLockfile</c> locked as long as it has the project open.</item>
/// <item>The descriptor lives in <c>Library/Pipeline</c>, so that folder is newer than the lock file once
/// this Editor has served commands. An Editor that is still starting, sits in Safe Mode or lacks the
/// package leaves it older, and is not worth waiting for here.</item>
/// </list>
/// </remarks>
internal static class EditorReloadProbe
{
    /// <summary>The state of the Editor that has <paramref name="projectPath"/> open.</summary>
    public static EditorLinkState GetState(string projectPath)
    {
        if (!IsAliveAfterServing(projectPath))
        {
            return EditorLinkState.Gone;
        }

        return File.Exists(Path.Combine(projectPath, "Library", "Pipeline", ".unity-pipeline-port"))
            ? EditorLinkState.Serving
            : EditorLinkState.Reloading;
    }

    private static bool IsAliveAfterServing(string projectPath)
    {
        var lockFile = Path.Combine(projectPath, "Temp", "UnityLockfile");
        var descriptorFolder = Path.Combine(projectPath, "Library", "Pipeline");
        try
        {
            return File.Exists(lockFile)
                   && Directory.Exists(descriptorFolder)
                   && Directory.GetLastWriteTimeUtc(descriptorFolder) > File.GetLastWriteTimeUtc(lockFile)
                   && IsLockHeld(lockFile, projectPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool IsLockHeld(string lockFile, string projectPath)
    {
        try
        {
            using (File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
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
