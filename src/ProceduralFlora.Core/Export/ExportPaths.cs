namespace ProceduralFlora.Export;

/// <summary>Shared lexical path checks for local export destinations.</summary>
/// <remarks>Does not resolve symbolic links, hard links, short names or provider-specific aliases.</remarks>
public static class ExportPaths
{
    /// <summary>Returns the directory used for desktop history and preset data.</summary>
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ProceduralFlora");

    /// <summary>Returns the active recent-plates file path.</summary>
    public static string HistoryPath => Path.Combine(DataDirectory, "latest-plates.json");

    /// <summary>Returns the active permanent preset file path.</summary>
    public static string LibraryPath => Path.Combine(DataDirectory, "preset-library.json");

    /// <summary>Rejects duplicate export destinations and paths reserved for application data.</summary>
    /// <param name="paths">Local file paths to validate together, before writing any output.</param>
    /// <exception cref="InvalidDataException">A path matches a reserved data file or another output path.</exception>
    public static void Validate(params string[] paths)
    {
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var seen = new HashSet<string>(comparer)
        {
            Path.GetFullPath(HistoryPath), Path.GetFullPath(LibraryPath),
        };
        foreach (string path in paths)
            if (!seen.Add(Path.GetFullPath(path)))
                throw new InvalidDataException("Export destinations must be distinct and separate from active application data: " + path);
    }
}
