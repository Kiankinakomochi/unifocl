using Xunit;

public sealed class EmbeddedPackageStaleScriptTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("unifocl-stale-scripts-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void RemovesScriptsOfAnotherVersionAndKeepsTheRest()
    {
        var package = Path.Combine(_root, "package");
        var kept = new[] { "package.json", "package.json.meta", "Editor.meta", "Editor/Current.cs", "Editor/Current.cs.meta", "Editor/notes.txt" };
        var stale = new[]
        {
            "Editor/Old.cs", "Editor/Old.cs.meta",
            "Editor/Gone.meta", "Editor/Gone/Gone.asmdef", "Editor/Gone/Gone.asmdef.meta", "Editor/Gone/Deep.meta", "Editor/Gone/Deep/A.cs",
        };
        Write(package, [.. kept, .. stale]);

        EditorDependencyInitializerService.RemoveStaleScripts(package, ["package.json", Path.Combine("Editor", "Current.cs")]);

        Assert.Equal(kept.Order(StringComparer.Ordinal), Files(package));
        Assert.False(Directory.Exists(Path.Combine(package, "Editor", "Gone")));
    }

    [Fact]
    public void DoesNotDeleteThroughLinks()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // Creating links needs extra rights there.
        }

        var checkout = Path.Combine(_root, "checkout");
        Write(checkout, ["Editor/Mine.cs"]);

        var linkedPackage = Path.Combine(_root, "linked");
        Directory.CreateSymbolicLink(linkedPackage, checkout);
        EditorDependencyInitializerService.RemoveStaleScripts(linkedPackage, []);

        var package = Directory.CreateDirectory(Path.Combine(_root, "package")).FullName;
        Directory.CreateSymbolicLink(Path.Combine(package, "Editor"), Path.Combine(checkout, "Editor"));
        EditorDependencyInitializerService.RemoveStaleScripts(package, []);

        Assert.Equal(["Editor/Mine.cs"], Files(checkout));
    }

    private static void Write(string root, string[] files)
    {
        foreach (var file in files)
        {
            var path = Path.Combine(root, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }
    }

    private static IEnumerable<string> Files(string root) =>
        Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
}
