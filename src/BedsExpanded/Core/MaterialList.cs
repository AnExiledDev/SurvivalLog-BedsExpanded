using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;

namespace BedsExpanded.Core;

/// <summary>Why a list from the settings cannot be used: a line for the log, and the reason to show the player.</summary>
public sealed record MaterialProblem(string Log, FilledPhrase Reason);

/// <summary>
/// A recipe's materials as the player writes them in the settings, id:count pairs ("20004:4, 20104:2"), and as the
/// recipe table holds them, each id once per piece.
/// </summary>
public static class MaterialList
{
    /// <summary>The most different materials a stock recipe asks for (1.1.20151), so the crafting menu has room for them.</summary>
    public const int MostKinds = 7;

    public const int MostOfOne = 99;

    /// <summary>The materials in <paramref name="text"/>, or why it cannot be read.</summary>
    public static bool TryParse(string? text, out int[] materials, [NotNullWhen(false)] out FilledPhrase? problem)
    {
        materials = Array.Empty<int>();
        problem = null;

        var pairs = (text ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Trim()).Where(pair => pair.Length > 0).ToList();

        if (pairs.Count == 0)
        {
            problem = Texts.ListProblems.Empty.With();

            return false;
        }

        var counts = new Dictionary<int, int>();
        var order = new List<int>();

        foreach (var pair in pairs)
        {
            var parts = pair.Split(':');

            if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count))
            {
                problem = Texts.ListProblems.NotAPair.With(pair);

                return false;
            }

            if (id <= 0 || count < 1 || count > MostOfOne)
            {
                problem = Texts.ListProblems.OutOfRange.With(pair, MostOfOne);

                return false;
            }

            if (!counts.ContainsKey(id)) order.Add(id);

            counts[id] = counts.TryGetValue(id, out var had) ? had + count : count;

            if (counts[id] > MostOfOne)
            {
                problem = Texts.ListProblems.TooManyOfOne.With(id, counts[id], MostOfOne);

                return false;
            }
        }

        if (order.Count > MostKinds)
        {
            problem = Texts.ListProblems.TooManyKinds.With(order.Count, MostKinds);

            return false;
        }

        materials = order.SelectMany(id => Enumerable.Repeat(id, counts[id])).ToArray();

        return true;
    }

    /// <summary>
    /// The materials to use: the player's, or the default when theirs cannot be used, with why. Theirs cannot be used
    /// when the text cannot be read, names an item the game does not have, holds a dye (each coloured recipe is these
    /// materials plus its dye), or matches another recipe's materials (a stock recipe's, or one <paramref name="taken"/>
    /// by another bed), since the game files recipes by their materials and only one of two alike could be crafted.
    /// </summary>
    /// <param name="taken">Each other bed's materials, and whether they are its default, kept for it in case it falls back.</param>
    /// <param name="recipeName">The name of what a stock recipe makes, in both languages, when it can be found.</param>
    public static (int[] Materials, MaterialProblem? Problem) Choose(string? text, BedKind kind, Func<int, bool> isItem, Func<IReadOnlyList<int>, int?> recipeUsing, IEnumerable<(BedKind Kind, IReadOnlyList<int> Materials, bool IsDefault)> taken, Func<int, Phrase?>? recipeName = null)
    {
        var standard = Standard(kind.Defaults.Materials);

        MaterialProblem Problem(string log, FilledPhrase reason) => new($"the materials '{text}' cannot be used: {log}", reason);

        if (string.IsNullOrWhiteSpace(text)) return (standard, Problem("it lists no materials", Texts.MaterialsNotes.Empty.With()));

        if (!TryParse(text, out var materials, out var problem)) return (standard, Problem(problem.En, Texts.MaterialsNotes.Unreadable.With(problem)));

        if (materials.Distinct().FirstOrDefault(id => !isItem(id)) is var missing and > 0) return (standard, Problem($"the game has no item {missing}", Texts.MaterialsNotes.NoSuchItem.With(missing)));

        if (materials.FirstOrDefault(Dyes.IsDye) is var dye and > 0) return (standard, Problem($"item {dye} is a dye, and picking a colour adds one when crafting", Texts.MaterialsNotes.Dye.With()));

        if (recipeUsing(materials) is int other)
        {
            var reason = recipeName?.Invoke(other) is { } made ? Texts.MaterialsNotes.RecipeUses.With(made) : Texts.MaterialsNotes.SomeRecipeUses.With();

            return (standard, Problem($"recipe {other} already uses them", reason));
        }

        var key = BedRows.MaterialKey(materials);

        foreach (var (bed, list, isDefault) in taken)
        {
            if (BedRows.MaterialKey(list) != key) continue;

            return isDefault
                ? (standard, Problem($"they are the {bed.Name}'s default materials", Texts.MaterialsNotes.OtherDefault.With(bed.Title)))
                : (standard, Problem($"the {bed.Name} already uses them", Texts.MaterialsNotes.OtherUses.With(bed.Title)));
        }

        return (materials, null);
    }

    /// <summary>The word a Returns list holds when taking the bed down gives nothing back.</summary>
    public const string NoItems = "none";

    /// <summary>
    /// What taking a bed made of <paramref name="materials"/> down gives back: <paramref name="percent"/> of them
    /// when <paramref name="text"/> is blank, nothing for "none", else the list as written. A list that cannot be used
    /// gives back the percent share, with why.
    /// </summary>
    public static (int[] Back, MaterialProblem? Problem) Returns(string? text, IReadOnlyList<int> materials, int percent, Func<int, bool> isItem)
    {
        var share = GivenBack(materials, percent);

        if (string.IsNullOrWhiteSpace(text)) return (share, null);

        if (text.Trim().Equals(NoItems, StringComparison.OrdinalIgnoreCase)) return (Array.Empty<int>(), null);

        if (!TryParse(text, out var back, out var problem)) return (share, new MaterialProblem($"the returns '{text}' cannot be used: {problem.En}", Texts.ReturnsNotes.Unreadable.With(problem)));

        if (back.Distinct().FirstOrDefault(id => !isItem(id)) is var missing and > 0) return (share, new MaterialProblem($"the returns '{text}' cannot be used: the game has no item {missing}", Texts.ReturnsNotes.NoSuchItem.With(missing)));

        return (back, null);
    }

    /// <summary>Pieces written back the way the settings hold them, "20102:3,20104:2", in the order they first appear.</summary>
    public static string Pairs(IEnumerable<int> pieces) => string.Join(",", pieces.GroupBy(id => id).Select(group => group.Key.ToString(CultureInfo.InvariantCulture) + ":" + group.Count().ToString(CultureInfo.InvariantCulture)));

    /// <summary>The share of its materials a bed gives back when taken down by default, about what the game's furniture gives.</summary>
    public const int DefaultReturnPercent = 50;

    /// <summary>
    /// What taking a bed down gives back: <paramref name="percent"/> of what it was made from. Each material gives
    /// back its share rounded down, then ones whose share was rounded down give one more, in the order listed, until
    /// that share of all the pieces (at least one, unless the share is 0) is back. No material comes back more than it
    /// went in.
    /// </summary>
    public static int[] GivenBack(IReadOnlyList<int> materials, int percent = DefaultReturnPercent)
    {
        var share = Math.Clamp(percent, 0, 100);
        var order = new List<int>();
        var counts = new Dictionary<int, int>();

        foreach (var id in materials)
        {
            if (!counts.ContainsKey(id)) order.Add(id);

            counts[id] = counts.TryGetValue(id, out var had) ? had + 1 : 1;
        }

        var back = order.ToDictionary(id => id, id => counts[id] * share / 100);
        var wanted = Math.Max(1, materials.Count * share / 100);
        var total = back.Values.Sum();

        foreach (var id in order)
        {
            if (total >= wanted) break;

            if (counts[id] * share % 100 == 0) continue;

            back[id]++;
            total++;
        }

        return order.SelectMany(id => Enumerable.Repeat(id, back[id])).ToArray();
    }

    /// <summary>A bed's default materials, which the mod itself writes, so one that does not parse is the mod's own mistake.</summary>
    public static int[] Standard(string text) => TryParse(text, out var materials, out var problem) ? materials : throw new ArgumentException($"the default materials '{text}' do not parse: {problem}", nameof(text));
}
