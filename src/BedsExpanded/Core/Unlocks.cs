using System;
using System.Collections.Generic;
using System.Linq;

namespace BedsExpanded.Core;

/// <summary>
/// The edits to the game's shops that sell the beds: the pre-disaster shops' stock lists, and how a live
/// shop's count follows a change in the stock setting. Each edit can run again on rows it already changed and leaves
/// them as they are.
/// </summary>
public static class Unlocks
{
    /// <summary>
    /// A shop's stock lists, the furniture ids and how many of each, with every one of <paramref name="ours"/> taken
    /// out and then each of <paramref name="wanted"/> with a count above 0 added at the end. Null when that changes
    /// nothing. A bed with no stock is left out, so the shop does not list it at all.
    /// </summary>
    public static (int[] Ids, int[] Counts)? Shop(IReadOnlyList<int> ids, IReadOnlyList<int> counts, IReadOnlyCollection<int> ours, IReadOnlyList<(int Id, int Count)> wanted)
    {
        var keptIds = new List<int>();
        var keptCounts = new List<int>();

        for (var i = 0; i < ids.Count; i++)
        {
            if (ours.Contains(ids[i])) continue;

            keptIds.Add(ids[i]);
            keptCounts.Add(i < counts.Count ? counts[i] : 0);
        }

        foreach (var (id, count) in Stocked(wanted))
        {
            keptIds.Add(id);
            keptCounts.Add(count);
        }

        var isSame = keptIds.SequenceEqual(ids) && keptCounts.SequenceEqual(counts.Take(ids.Count)) && counts.Count == ids.Count;

        return isSame ? null : (keptIds.ToArray(), keptCounts.ToArray());
    }

    /// <summary>The beds a shop lists and their stock: each one wanted with a count above 0, in the same order.</summary>
    public static IReadOnlyList<(int Id, int Count)> Stocked(IReadOnlyList<(int Id, int Count)> wanted) => wanted.Where(pair => pair.Count > 0).ToList();

    /// <summary>
    /// A live shop's count of one bed after the stock setting goes from <paramref name="before"/> to
    /// <paramref name="after"/>: moved by the difference, so ones already bought stay bought, never below none and
    /// never above a full shop.
    /// </summary>
    public static int NewStock(int current, int before, int after) => Math.Clamp(current + after - before, 0, Math.Max(0, after));
}
