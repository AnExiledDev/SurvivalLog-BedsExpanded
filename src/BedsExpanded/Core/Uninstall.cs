using System.Collections.Generic;

namespace BedsExpanded.Core;

/// <summary>
/// What Uninstall prep turns the beds' own ids into, so a save made with it on loads cleanly without the mod. A
/// game without the mod drops an item it does not know when it loads, so a bed package becomes a Wooden Bed
/// package (ours are copies of it, so its size and weight stay the same). A shop
/// stops selling the beds, and the pre-disaster purchase record counts each one bought as a Wooden Bed.
/// Placed and packed beds need nothing here: every save already writes them as Wooden Beds.
/// </summary>
public static class Uninstall
{
    /// <summary>
    /// The Wooden Bed package a bed package becomes, or null for any other item. A coloured bed package becomes
    /// the Wooden Bed package of the same colour.
    /// </summary>
    public static int? StockItem(int itemId, IReadOnlyList<BedKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Item == itemId) return kinds[i].Stock.Item;

        return Dyes.OfPackage(itemId, kinds) is var (_, dye) ? Dyes.StockIds(dye).Item : null;
    }

    /// <summary>The Wooden Bed a bed's furniture id becomes, or null for any other furniture.</summary>
    public static int? StockFurniture(int furnitureId, IReadOnlyList<BedKind> kinds)
    {
        for (var i = 0; i < kinds.Count; i++)
            if (kinds[i].Ids.Furniture == furnitureId) return kinds[i].Stock.Furniture;

        return null;
    }

    /// <summary>
    /// The moves that turn the beds in a purchase record into Wooden Beds: take <c>Count</c> off
    /// <c>From</c> and add it to <c>To</c>. Records of anything else stay as they are.
    /// </summary>
    public static List<(int From, int To, int Count)> LedgerMoves(IEnumerable<KeyValuePair<int, int>> records, IReadOnlyList<BedKind> kinds)
    {
        var moves = new List<(int From, int To, int Count)>();

        foreach (var record in records)
            if (record.Value > 0 && StockFurniture(record.Key, kinds) is int stock) moves.Add((record.Key, stock, record.Value));

        return moves;
    }
}
