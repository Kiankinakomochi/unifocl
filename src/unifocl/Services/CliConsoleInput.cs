internal static class CliConsoleInput
{
    /// <summary>
    /// Whether a person can press keys in this process. False for redirected stdin, where
    /// <see cref="Console.KeyAvailable"/> and <see cref="Console.ReadKey(bool)"/> throw, and for agentic runs,
    /// whose caller only reads the final response envelope.
    /// </summary>
    public static bool CanReadKeys => !CliRuntimeState.SuppressConsoleOutput && !Console.IsInputRedirected;
}
