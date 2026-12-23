namespace BedsExpanded.Tests;

/// <summary>Files outside the test output: the mod's source, and game-ref in the SurvivalLog folder above it.</summary>
internal static class Repo
{
    /// <summary>The path in the nearest folder above the tests that has it.</summary>
    public static string Above(params string[] parts)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());

            if (File.Exists(path) || Directory.Exists(path)) return path;
        }

        throw new FileNotFoundException($"no {Path.Combine(parts)} above the tests");
    }
}
