using System;
using System.Collections.Generic;
using System.Linq;

namespace BedsExpanded.Core;

/// <summary>
/// A bed is saved as the Wooden Bed it copies, so a save still loads after the mod is removed (the game cannot
/// create a furniture whose id it does not know). The furniture's save has a name field the game only uses for the
/// player, so the bed writes a marker there saying which bed it is and which ids it swapped; on load with the
/// mod present those ids turn back. Without the mod the marker is ignored and the player has a Wooden Bed.
/// </summary>
public static class SaveTwin
{
    /// <summary>What every bed's marker starts with.</summary>
    public const string MarkerStart = "BedsExpanded.Bed";

    private const char Placed = 'a';
    private const char Packed = 'b';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public string? Name;
    }

    /// <summary>Swaps a bed's ids for its stock twin's and marks them. False when there was nothing of ours to swap.</summary>
    public static bool ToStock(ref Fields save, IReadOnlyList<BedKind> kinds)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var kind in kinds)
        {
            var swapped = "";

            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.Stock.Furniture;
                swapped += Placed;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.Stock.Furniture;
                swapped += Packed;
            }

            if (swapped.Length == 0) continue;

            save.Name = kind.SaveMarker + swapped;

            return true;
        }

        return false;
    }

    /// <summary>Turns marked stock ids back into the bed's and clears the marker. False when the save is not a marked bed.</summary>
    public static bool FromStock(ref Fields save, IReadOnlyList<BedKind> kinds)
    {
        if (save.Name == null) return false;

        foreach (var kind in kinds)
        {
            if (!save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal)) continue;

            var swapped = save.Name.Substring(kind.SaveMarker.Length);

            if (swapped.IndexOf(Placed) >= 0 && save.AgentConfigId == kind.Stock.Furniture) save.AgentConfigId = kind.Ids.Furniture;

            if (swapped.IndexOf(Packed) >= 0 && save.IsBagFurniture && save.BagFurnitureConfigId == kind.Stock.Furniture) save.BagFurnitureConfigId = kind.Ids.Furniture;

            save.Name = null;

            return true;
        }

        return false;
    }

    /// <summary>
    /// The beds a save may turn back into: all but <paramref name="skipped"/>, the ones whose rows could not be added.
    /// Those stay the Wooden Beds they were saved as, because the game cannot create a furniture it has no row for.
    /// </summary>
    public static IReadOnlyList<BedKind> Loadable(IReadOnlyList<BedKind> kinds, IReadOnlyCollection<BedKind> skipped) =>
        skipped.Count == 0 ? kinds : kinds.Where(kind => !skipped.Contains(kind)).ToList();
}
