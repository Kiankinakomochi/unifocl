/// <summary>
/// Validates <c>asset create-script &lt;name&gt; &lt;path&gt;</c> input. Unlike <c>make</c>, the command names an
/// exact target, so bad input is rejected instead of being sanitized or made unique.
/// </summary>
internal static class AssetCreateScriptArguments
{
    public const string Usage =
        "usage: asset create-script <name> <path> [--dry-run]  (path is a folder under Assets or the target .cs file; quote paths with spaces)";

    private static readonly HashSet<string> ReservedKeywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
    };

    /// <param name="tokens">Full command tokens: asset create-script &lt;name&gt; &lt;path&gt;, flags already removed.</param>
    public static bool TryResolve(
        IReadOnlyList<string> tokens,
        string projectPath,
        out string typeName,
        out string assetPath,
        out string error)
    {
        typeName = string.Empty;
        assetPath = string.Empty;
        error = string.Empty;

        if (tokens.Count != 4)
        {
            error = Usage;
            return false;
        }

        var name = tokens[2];
        if (!IsValidTypeName(name))
        {
            error = $"invalid class name '{name}': use a C# identifier without extension that is not a reserved keyword";
            return false;
        }

        var normalizedPath = tokens[3].Replace('\\', '/').TrimEnd('/');
        if (!IsUnderAssets(normalizedPath))
        {
            error = $"invalid path '{tokens[3]}': scripts must be created under Assets";
            return false;
        }

        string target;
        if (normalizedPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            var fileName = normalizedPath[(normalizedPath.LastIndexOf('/') + 1)..];
            if (!fileName.Equals($"{name}.cs", StringComparison.Ordinal))
            {
                error = $"invalid path '{tokens[3]}': file name must be {name}.cs to match the class name";
                return false;
            }

            target = normalizedPath;
        }
        else
        {
            target = $"{normalizedPath}/{name}.cs";
        }

        var absoluteTarget = Path.Combine(projectPath, target);
        if (File.Exists(absoluteTarget) || Directory.Exists(absoluteTarget))
        {
            error = $"asset already exists: {target}";
            return false;
        }

        typeName = name;
        assetPath = target;
        return true;
    }

    private static bool IsValidTypeName(string name)
    {
        return name.Length > 0
               && (char.IsLetter(name[0]) || name[0] == '_')
               && name.All(ch => char.IsLetterOrDigit(ch) || ch == '_')
               && !ReservedKeywords.Contains(name);
    }

    private static bool IsUnderAssets(string path)
    {
        var segments = path.Split('/');
        return segments[0].Equals("Assets", StringComparison.Ordinal)
               && segments.All(segment => segment.Length > 0 && !segment.Contains("..", StringComparison.Ordinal));
    }
}
