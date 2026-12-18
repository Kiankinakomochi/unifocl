using Xunit;

public sealed class AssetCreateScriptArgumentsTests : IDisposable
{
    private readonly string _projectPath = Directory.CreateTempSubdirectory("unifocl-script-").FullName;

    public void Dispose() => Directory.Delete(_projectPath, recursive: true);

    [Theory]
    [InlineData("Foo Assets", "Assets/Foo.cs")]
    [InlineData("Foo Assets/Scripts/", "Assets/Scripts/Foo.cs")]
    [InlineData("Foo \"Assets/My Scripts\"", "Assets/My Scripts/Foo.cs")]
    [InlineData("_Foo2 Assets/Scripts/_Foo2.cs", "Assets/Scripts/_Foo2.cs")]
    public void TryResolve_AcceptsFolderOrFilePath(string arguments, string expectedPath)
    {
        Assert.True(TryResolve(arguments, out var typeName, out var assetPath, out var error), error);
        Assert.Equal(expectedPath, assetPath);
        Assert.Equal(Path.GetFileNameWithoutExtension(expectedPath), typeName);
    }

    [Theory]
    [InlineData("Foo", "usage:")]
    [InlineData("Foo Assets/My Scripts", "usage:")]
    [InlineData("2Foo Assets", "invalid class name")]
    [InlineData("Foo-Bar Assets", "invalid class name")]
    [InlineData("Foo.cs Assets", "invalid class name")]
    [InlineData("class Assets", "invalid class name")]
    [InlineData("Foo Scripts", "under Assets")]
    [InlineData("Foo AssetsOther", "under Assets")]
    [InlineData("Foo /tmp", "under Assets")]
    [InlineData("Foo Assets/../Other", "under Assets")]
    [InlineData("Foo Assets/Bar.cs", "must be Foo.cs")]
    public void TryResolve_RejectsBadInput(string arguments, string expectedError)
    {
        Assert.False(TryResolve(arguments, out _, out _, out var error));
        Assert.Contains(expectedError, error);
    }

    [Fact]
    public void TryResolve_RejectsExistingFile()
    {
        Directory.CreateDirectory(Path.Combine(_projectPath, "Assets"));
        File.WriteAllText(Path.Combine(_projectPath, "Assets", "Foo.cs"), string.Empty);

        Assert.False(TryResolve("Foo Assets", out _, out _, out var error));
        Assert.Contains("already exists", error);
    }

    private bool TryResolve(string arguments, out string typeName, out string assetPath, out string error)
    {
        var tokens = ProjectViewServiceUtils.Tokenize($"asset create-script {arguments}");
        return AssetCreateScriptArguments.TryResolve(tokens, _projectPath, out typeName, out assetPath, out error);
    }
}
