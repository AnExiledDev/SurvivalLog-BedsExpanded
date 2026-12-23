using System.Text.RegularExpressions;

namespace BedsExpanded.Tests;

/// <summary>
/// One hook the mod places: the file it is in, the game class as the source writes it, the method, and every full
/// name that class could have in that file.
/// </summary>
internal sealed record ModHook(string File, string Type, string Method, IReadOnlyList<string> FullNames);

/// <summary>
/// Reads the mod's hooks from its source. Every hook goes in through PatchKit.Patch(typeof(Hooks), typeof(GameClass),
/// "Method", ...). Any other way of placing one (another Patch overload, a [HarmonyPatch] class, PatchAll) comes back
/// as unread, so a hook the tests can't follow fails them instead of slipping past.
/// </summary>
internal static class ModHooks
{
    private static readonly Regex Hook = new(@"\.Patch(?:OrThrow)?\(\s*typeof\(\s*[\w.]+\s*\)\s*,\s*typeof\(\s*(?<type>[\w.]+)\s*\)\s*,\s*""(?<method>\w+)""");
    private static readonly Regex AnyHook = new(@"\.Patch(?:OrThrow)?\(|\.PatchAll\(|\[HarmonyPatch");
    private static readonly Regex Using = new(@"^\s*using\s+(?:(?<alias>\w+)\s*=\s*)?(?<name>[\w.]+)\s*;", RegexOptions.Multiline);
    private static readonly Regex Namespace = new(@"^\s*namespace\s+(?<name>[\w.]+)", RegexOptions.Multiline);
    private static readonly Regex CommentLine = new(@"^\s*//.*$", RegexOptions.Multiline);

    /// <summary>The hooks in every source file of the mod, and the hook calls that aren't in the form the tests read.</summary>
    public static (List<ModHook> Hooks, List<string> Unread) InMod()
    {
        var src = Repo.Above("src", "BedsExpanded");
        var hooks = new List<ModHook>();
        var unread = new List<string>();

        foreach (var path in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            var file = Path.GetRelativePath(src, path);

            if (IsBuildOutput(file)) continue;

            var (fileHooks, fileUnread) = In(file, File.ReadAllText(path));

            hooks.AddRange(fileHooks);
            unread.AddRange(fileUnread);
        }

        return (hooks, unread);
    }

    /// <summary>The hooks in one file's source. Comment lines are skipped, so a hook named in a comment doesn't count.</summary>
    public static (List<ModHook> Hooks, List<string> Unread) In(string file, string source)
    {
        var code = CommentLine.Replace(source, "");
        var placed = Hook.Matches(code).ToList();
        var read = placed.Select(match => match.Index).ToHashSet();
        var hooks = placed.Select(match => new ModHook(file, match.Groups["type"].Value, match.Groups["method"].Value, FullNames(code, match.Groups["type"].Value))).ToList();
        var unread = AnyHook.Matches(code).Where(match => !read.Contains(match.Index)).Select(match => $"{file}: {LineAt(code, match.Index)}").ToList();

        return (hooks, unread);
    }

    /// <summary>
    /// The full names a class written in a file could have, the places C# looks: an alias, each using, the file's
    /// namespace and the ones it sits in, then the name as written.
    /// </summary>
    private static List<string> FullNames(string code, string type)
    {
        var first = type.Split('.')[0];
        var rest = type[first.Length..];
        var names = new List<string>();

        foreach (Match match in Using.Matches(code))
        {
            var name = match.Groups["name"].Value;

            if (!match.Groups["alias"].Success) names.Add(name + "." + type);
            else if (match.Groups["alias"].Value == first) names.Add(name + rest);
        }

        for (var ns = Namespace.Match(code).Groups["name"].Value; ns.Length > 0; ns = ns.Contains('.') ? ns[..ns.LastIndexOf('.')] : "")
        {
            names.Add(ns + "." + type);
        }

        names.Add(type);

        return names;
    }

    private static bool IsBuildOutput(string file) => file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");

    private static string LineAt(string code, int index)
    {
        var start = code.LastIndexOf('\n', index) + 1;
        var end = code.IndexOf('\n', index);

        return code[start..(end < 0 ? code.Length : end)].Trim();
    }
}
