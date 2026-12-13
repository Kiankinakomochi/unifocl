using System.Runtime.InteropServices;
using Xunit;

public sealed class CliUpdateTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("unifocl-update-tests-").FullName;

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Theory]
    [InlineData("OSX", Architecture.Arm64, "unifocl-4.0.0-macos-arm64.tar.gz", "unifocl")]
    [InlineData("WINDOWS", Architecture.X64, "unifocl-4.0.0-win-x64.zip", "unifocl.exe")]
    [InlineData("LINUX", Architecture.X64, "unifocl-4.0.0-linux-x64.tar.gz", "unifocl")]
    public void SelectReleaseAsset_PicksThePlatformBuild(
        string platform, Architecture architecture, string expectedAsset, string expectedExecutable)
    {
        Assert.True(ProjectLifecycleService.TryResolvePlatformUpdateSpec(
            OSPlatform.Create(platform), architecture, out var spec, out _));

        var asset = ProjectLifecycleService.SelectReleaseAsset(CreateRelease(includeLinux: true), spec);

        Assert.Equal(expectedAsset, asset?.Name);
        Assert.Equal(expectedExecutable, spec.ExecutableName);
    }

    [Theory]
    [InlineData("LINUX", Architecture.Arm64)]
    [InlineData("OSX", Architecture.X64)]
    [InlineData("FREEBSD", Architecture.X64)]
    public void TryResolvePlatformUpdateSpec_RejectsPlatformsWithoutBuilds(string platform, Architecture architecture)
    {
        Assert.False(ProjectLifecycleService.TryResolvePlatformUpdateSpec(
            OSPlatform.Create(platform), architecture, out _, out var error));
        Assert.Contains("unsupported update target", error);
        Assert.Contains(architecture.ToString(), error);
    }

    [Fact]
    public void SelectReleaseAsset_ReleaseWithoutLinuxBuild_ExplainsWhatIsMissing()
    {
        Assert.True(ProjectLifecycleService.TryResolvePlatformUpdateSpec(
            OSPlatform.Linux, Architecture.X64, out var spec, out _));
        var release = CreateRelease(includeLinux: false);

        Assert.Null(ProjectLifecycleService.SelectReleaseAsset(release, spec));
        Assert.Contains("v4.0.0 has no Linux x64 build", ProjectLifecycleService.DescribeMissingAsset(release, spec));
    }

    [Fact]
    public void Replace_SwapsContentAndSetsExecutableBit()
    {
        var source = WriteFile("new", "new");
        var target = WriteFile("unifocl", "old");

        ExecutableReplacer.Replace(source, target);

        Assert.Equal("new", File.ReadAllText(target));
        Assert.Equal(2, Directory.GetFiles(_directory).Length);
        if (!OperatingSystem.IsWindows())
        {
            Assert.True(File.GetUnixFileMode(target).HasFlag(UnixFileMode.UserExecute | UnixFileMode.OtherExecute));
        }
    }

    [Fact]
    public void Replace_KeepsSymlinkAndReplacesItsTarget()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var source = WriteFile("new", "new");
        var target = WriteFile("unifocl-real", "old");
        var link = Path.Combine(_directory, "unifocl");
        File.CreateSymbolicLink(link, target);

        Assert.Equal(target, ExecutableReplacer.Replace(source, link));
        Assert.Equal("new", File.ReadAllText(target));
        Assert.Equal(target, new FileInfo(link).LinkTarget);
    }

    [Fact]
    public void Replace_FailureLeavesTargetUntouched()
    {
        var target = WriteFile("unifocl", "old");

        Assert.Throws<FileNotFoundException>(
            () => ExecutableReplacer.Replace(Path.Combine(_directory, "missing"), target));

        Assert.Equal("old", File.ReadAllText(target));
        Assert.Single(Directory.GetFiles(_directory));
    }

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static ProjectLifecycleService.ReleaseInfo CreateRelease(bool includeLinux)
    {
        var names = new List<string>
        {
            "install.ps1",
            "install.sh",
            "unifocl-4.0.0-checksums.txt",
            "unifocl-4.0.0-macos-arm64.tar.gz",
            "unifocl-4.0.0-win-x64.zip",
            "unifocl-4.0.0.tar.gz"
        };
        if (includeLinux)
        {
            names.Add("unifocl-4.0.0-linux-x64.tar.gz");
        }

        return new ProjectLifecycleService.ReleaseInfo(
            "v4.0.0",
            names.ConvertAll(name => new ProjectLifecycleService.ReleaseAsset(name, $"https://example.invalid/{name}")));
    }
}
