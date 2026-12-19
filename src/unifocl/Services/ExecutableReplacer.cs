/// <summary>
/// Swaps an installed executable for a new one without ever exposing a partial file at the target path.
/// </summary>
internal static class ExecutableReplacer
{
    private const UnixFileMode EXECUTABLE_MODE =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    /// <summary>
    /// Returns the path that was replaced: the link target when <paramref name="targetPath"/> is a symlink.
    /// On failure the target is left untouched and the exception propagates.
    /// </summary>
    public static string Replace(string sourcePath, string targetPath)
    {
        var resolvedTarget = File.ResolveLinkTarget(targetPath, returnFinalTarget: true)?.FullName
                             ?? Path.GetFullPath(targetPath);

        // rename(2) is atomic only within one filesystem, so the new file must sit beside the target.
        // Writing into the target directly fails with ETXTBSY on Linux while it is running.
        var stagedPath = $"{resolvedTarget}.update-{Guid.NewGuid():N}";
        try
        {
            File.Copy(sourcePath, stagedPath);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(stagedPath, EXECUTABLE_MODE);
            }

            File.Move(stagedPath, resolvedTarget, overwrite: true);
            return resolvedTarget;
        }
        catch
        {
            File.Delete(stagedPath);
            throw;
        }
    }
}
