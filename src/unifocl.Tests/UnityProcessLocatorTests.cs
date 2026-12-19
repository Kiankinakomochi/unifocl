using Xunit;

public class UnityProcessLocatorTests
{
    private const string Project = "/home/dev/My Game";

    [Theory]
    [InlineData("Unity", true)]
    [InlineData("Unity Editor", true)]
    [InlineData("Unity Main Thre", true)]
    [InlineData("Unity Hub", false)]
    [InlineData("unityhub", false)]
    [InlineData("Unity.Licensing.Client", false)]
    [InlineData("UnityPackageManager", false)]
    public void IsEditorProcessName_MatchesOnlyEditors(string name, bool expected)
    {
        Assert.Equal(expected, UnityProcessLocator.IsEditorProcessName(name));
    }

    [Theory]
    [InlineData("unityhub", true)]
    [InlineData("Unity Hub", true)]
    [InlineData("Unity Hub Helper", true)]
    [InlineData("Unity", false)]
    public void IsHubProcessName_MatchesOnlyHub(string name, bool expected)
    {
        Assert.Equal(expected, UnityProcessLocator.IsHubProcessName(name));
    }

    [Theory]
    [InlineData("-projectPath", "/home/dev/My Game", true)]
    [InlineData("-projectpath", "/home/dev/My Game/", true)]
    [InlineData("-projectPath", "/home/dev/My Game 2", false)]
    [InlineData("-projectPath", "/var/lib/agent/client", false)]
    [InlineData("-projectPath", ".", true)]
    public void IsEditorCommandLineForProject_ComparesProjectArgument(string flag, string path, bool expected)
    {
        Assert.Equal(expected, UnityProcessLocator.IsEditorCommandLineForProject(["/opt/Unity", flag, path, "-batchmode"], Project));
    }

    [Fact]
    public void IsEditorCommandLineForProject_UnknownProjectCountsAsMatch()
    {
        Assert.True(UnityProcessLocator.IsEditorCommandLineForProject([], Project));
        Assert.True(UnityProcessLocator.IsEditorCommandLineForProject(["/opt/Unity"], Project));
    }
}
