using Xunit;

public sealed class BuildScenesSetArgumentsTests : IDisposable
{
    private readonly string _projectPath = Directory.CreateTempSubdirectory("unifocl-scenes-").FullName;

    public void Dispose() => Directory.Delete(_projectPath, recursive: true);

    [Theory]
    [InlineData("/build scenes set [\"Assets/A.unity\",\"Assets/My Scenes/B.unity\"]", false)]
    [InlineData("/build scenes set '[ \"Assets/A.unity\", \"Assets/My Scenes/B.unity\" ]'", false)]
    [InlineData("/BUILD scenes SET [\"Assets/A.unity\",\"Assets/My Scenes/B.unity\"] --dry-run", true)]
    [InlineData("/build scenes set --dry-run [\"Assets/A.unity\",\"Assets/My Scenes/B.unity\"]", true)]
    public void TryParse_KeepsPathsOrderAndFlag(string input, bool expectedDryRun)
    {
        Assert.True(BuildScenesSetArguments.TryParse(input, out var scenes, out var dryRun, out var error), error);
        Assert.Equal(["Assets/A.unity", "Assets/My Scenes/B.unity"], scenes);
        Assert.Equal(expectedDryRun, dryRun);
    }

    [Theory]
    [InlineData("[\"Assets/a \\\"b\\\" c.unity\"]", "Assets/a \"b\" c.unity")]
    [InlineData("[\"Assets/a\\\"b.unity\"] --dry-run", "Assets/a\"b.unity")]
    [InlineData("'[\"Assets/Alice's  Room.unity\"]'", "Assets/Alice's  Room.unity")]
    [InlineData("[\"Assets/x --dry-run\"]", "Assets/x --dry-run")]
    public void TryParse_PreservesQuotesAndSpacesInsidePaths(string json, string expected)
    {
        Assert.True(BuildScenesSetArguments.TryParse($"/build scenes set {json}", out var scenes, out _, out var error), error);
        Assert.Equal(expected, Assert.Single(scenes));
    }

    [Fact]
    public void TryParse_SurvivesExecArgumentParsing()
    {
        string[] args = ["exec", "/build scenes set [\"Assets/My Scenes/B.unity\"]", "--agentic"];
        Assert.True(CliCommandParsingService.TryParseExecLaunchOptions(args, out var options, out _));

        Assert.True(BuildScenesSetArguments.TryParse(options!.CommandText, out var scenes, out _, out var error), error);
        Assert.Equal("Assets/My Scenes/B.unity", Assert.Single(scenes));
    }

    [Theory]
    [InlineData("", "usage:")]
    [InlineData(" --dry-run", "usage:")]
    [InlineData(" [\"Assets/A.unity\"", "invalid JSON")]
    [InlineData(" Assets/A.unity", "invalid JSON")]
    [InlineData(" {\"scenes\":[]}", "expected a JSON array")]
    [InlineData(" [1]", "invalid scene entry 1")]
    [InlineData(" []", "at least one scene")]
    [InlineData(" [\"Assets/A.unity\",\"Assets/A.unity\"]", "more than once")]
    public void TryParse_RejectsBadInput(string suffix, string expectedError)
    {
        Assert.False(BuildScenesSetArguments.TryParse($"/build scenes set{suffix}", out _, out _, out var error));
        Assert.Contains(expectedError, error);
    }

    [Theory]
    [InlineData("Assets/Missing.unity", "not found")]
    [InlineData("Assets/../Other.unity", "under Assets")]
    [InlineData("/tmp/Other.unity", "under Assets")]
    [InlineData("Assets/Main.prefab", ".unity file")]
    public void TryValidateScenes_RejectsMissingOrOutsideScenes(string path, string expectedError)
    {
        Assert.False(BuildScenesSetArguments.TryValidateScenes(_projectPath, [path], out var error));
        Assert.Contains(expectedError, error);
    }

    [Fact]
    public void TryValidateScenes_AcceptsExistingScene()
    {
        Directory.CreateDirectory(Path.Combine(_projectPath, "Assets", "My Scenes"));
        File.WriteAllText(Path.Combine(_projectPath, "Assets", "My Scenes", "B.unity"), string.Empty);

        Assert.True(BuildScenesSetArguments.TryValidateScenes(_projectPath, ["Assets/My Scenes/B.unity"], out var error), error);
    }

    [Theory]
    [InlineData("/build scenes", "/build scenes")]
    [InlineData("/build scenes set [\"Assets/A.unity\"]", "/build scenes set")]
    [InlineData("/asset create-script Foo Assets", "/asset create-script")]
    public void Catalog_RoutesCommand(string input, string expectedTrigger)
    {
        var matched = CliCommandParsingService.MatchCommand(input, CliCommandCatalog.CreateRootCommands());
        Assert.Equal(expectedTrigger, matched?.Trigger);
    }
}
