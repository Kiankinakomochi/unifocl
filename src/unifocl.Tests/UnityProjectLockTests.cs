using Xunit;

public sealed class UnityProjectLockTests : IDisposable
{
    private readonly string _project = Directory.CreateTempSubdirectory("unifocl-project-lock-").FullName;

    public void Dispose() => Directory.Delete(_project, recursive: true);

    [Fact]
    public void NoLockFile_NoEditor()
    {
        Assert.False(DaemonControlService.IsUnityClientActiveForProject(_project));
    }

    [Fact]
    public void OnlyAHeldLockMeansAnEditorHasTheProjectOpen()
    {
        var lockFile = Path.Combine(Directory.CreateDirectory(Path.Combine(_project, "Temp")).FullName, "UnityLockfile");
        File.WriteAllText(lockFile, string.Empty);

        // Left behind by a killed Editor. Other Unity processes on the machine do not matter.
        Assert.False(DaemonControlService.IsUnityClientActiveForProject(_project));

        using (File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.True(DaemonControlService.IsUnityClientActiveForProject(_project));
        }
    }
}
