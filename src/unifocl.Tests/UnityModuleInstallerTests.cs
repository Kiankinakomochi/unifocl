using Xunit;

public class UnityModuleInstallerTests
{
    private const string Version = "6000.6.6f1";

    // Taken from `unity install-modules --list --format json` on macOS, cut to the relevant fields. On
    // this host Unity offers no windows-il2cpp.
    private const string MacList =
        """
        {"success":true,"command":"install-modules","data":{"items":[
          {"id":"android","name":"Android Build Support","status":"Installed","isInstalled":true},
          {"id":"linux-il2cpp","name":"Linux Build Support (IL2CPP)","status":"Available","isInstalled":false},
          {"id":"linux-mono","name":"Linux Build Support (Mono)","status":"Available","isInstalled":false},
          {"id":"mac-il2cpp","name":"Mac Build Support (IL2CPP)","status":"Installed","isInstalled":true},
          {"id":"webgl","name":"Web Build Support","status":"Available","isInstalled":false},
          {"id":"ios","name":"iOS Build Support","status":"Installed","isInstalled":true},
          {"id":"windows-mono","name":"Windows Build Support (Mono)","status":"Installed","isInstalled":true}
        ],"total":7},"errors":[],"warnings":["installed in more than one folder"]}
        """;

    private static UnityCommandTransport.ProcessRun Run(int exitCode, string stdout = "", string stderr = "", bool timedOut = false) =>
        new(exitCode, stdout, stderr, timedOut);

    [Theory]
    [InlineData("StandaloneWindows64", "windows-mono", true)]
    [InlineData("StandaloneOSX", "mac-il2cpp", true)]
    [InlineData("StandaloneLinux64", "linux-il2cpp", false)]
    [InlineData("Android", "android", true)]
    [InlineData("iOS", "ios", true)]
    [InlineData("WebGL", "webgl", false)]
    public void PicksAModuleTheHostOffers(string target, string expectedId, bool installed)
    {
        var (modules, error) = UnityModuleInstaller.ParseList(Run(0, MacList));

        Assert.Null(error);
        var module = UnityModuleInstaller.Select(modules, UnityModuleInstaller.ModuleIdsFor(target));
        Assert.NotNull(module);
        Assert.Equal(expectedId, module.Id);
        Assert.Equal(installed, module.IsInstalled);
    }

    [Fact]
    public void PrefersIl2CppWhereTheHostOffersIt()
    {
        UnityModule[] windowsHost = [new("windows-mono", "", false), new("windows-il2cpp", "", false), new("mac-mono", "", false)];

        Assert.Equal("windows-il2cpp", UnityModuleInstaller.Select(windowsHost, UnityModuleInstaller.ModuleIdsFor("StandaloneWindows64"))?.Id);
        Assert.Equal("mac-mono", UnityModuleInstaller.Select(windowsHost, UnityModuleInstaller.ModuleIdsFor("StandaloneOSX"))?.Id);
    }

    [Fact]
    public void UnknownTargetsAndMissingModulesSelectNothing()
    {
        Assert.Empty(UnityModuleInstaller.ModuleIdsFor("PS5"));
        Assert.Null(UnityModuleInstaller.Select([], ["webgl"]));
    }

    [Fact]
    public void ListFailureKeepsTheCliMessage()
    {
        var (modules, error) = UnityModuleInstaller.ParseList(Run(
            6,
            """{"success":false,"data":null,"errors":[{"code":"COMMAND_FAILED","message":"No editor found for version \"6000.1.1f1\"."}]}"""));

        Assert.Empty(modules);
        Assert.Equal("No editor found for version \"6000.1.1f1\".", error);
    }

    [Fact]
    public void ListWithoutJsonReportsStderr()
    {
        var (_, error) = UnityModuleInstaller.ParseList(Run(2, stderr: "error: unknown option '--list'"));

        Assert.Equal("unknown option '--list'", error);
    }

    [Fact]
    public void InstallIsNonInteractiveAndBoundsTheLockWait()
    {
        var args = UnityModuleInstaller.BuildInstallArguments(Version, "webgl");

        Assert.Equal("install-modules", args[0]);
        Assert.Equal(Version, args[args.IndexOf("--editor-version") + 1]);
        Assert.Equal("webgl", args[args.IndexOf("--module") + 1]);
        Assert.Equal("120", args[args.IndexOf("--timeout") + 1]);
        Assert.Contains("--non-interactive", args);
        Assert.DoesNotContain("--accept-eula", args);
    }

    [Fact]
    public void SuccessfulInstallHasNoError()
    {
        Assert.Null(UnityModuleInstaller.DescribeFailure(Run(0, """{"type":"result","success":true,"data":{}}"""), Version, "webgl"));
    }

    [Theory]
    [InlineData("Accept the license agreement with --accept-eula to continue.", "")]
    [InlineData("No modules were installed.", "Android SDK and NDK License Terms from Google: pass --accept-eula")]
    public void LicenseFailureNamesTheCommandToRun(string message, string stderr)
    {
        var stdout = $$"""
            {"type":"progress","message":"Resolving"}
            {"type":"result","success":false,"errors":[{"code":"COMMAND_FAILED","message":"{{message}}"}]}
            """;

        var error = UnityModuleInstaller.DescribeFailure(Run(6, stdout, stderr), Version, "android");

        Assert.NotNull(error);
        Assert.Contains("accept yourself", error);
        Assert.Contains($"unity install-modules --editor-version {Version} --module android", error);
        Assert.DoesNotContain("--module android --accept-eula", error);
    }

    [Fact]
    public void OtherFailuresSayWhatHappened()
    {
        var busy = UnityModuleInstaller.DescribeFailure(
            Run(9, """{"type":"result","success":false,"errors":[{"code":"INSTALL_LOCK_BUSY","message":"Another install is in progress."}]}"""), Version, "webgl");
        Assert.Contains("still running", busy);
        Assert.Contains("Another install is in progress.", busy);

        var unavailable = UnityModuleInstaller.DescribeFailure(
            Run(6, """{"type":"result","success":false,"errors":[{"code":"COMMAND_FAILED","message":"No modules found to install."}]}"""), Version, "webgl");
        Assert.Contains("code 6: No modules found to install.", unavailable);

        Assert.Contains("download service", UnityModuleInstaller.DescribeFailure(Run(7, stderr: "error: offline"), Version, "webgl"));
        Assert.Contains("was stopped", UnityModuleInstaller.DescribeFailure(Run(-1, timedOut: true), Version, "webgl"));
    }

    [Fact]
    public void ProgressFramesBecomeShortLines()
    {
        Assert.Equal("Web Build Support download 40%", UnityModuleInstaller.FormatProgress("""{"type":"progress","name":"Web Build Support","phase":"download","pct":47.9}"""));
        Assert.Equal("Resolving", UnityModuleInstaller.FormatProgress("""{"type":"progress","message":"Resolving"}"""));
        Assert.Null(UnityModuleInstaller.FormatProgress("""{"type":"result","success":true}"""));
        Assert.Equal("plain text", UnityModuleInstaller.FormatProgress("plain text"));
    }
}
