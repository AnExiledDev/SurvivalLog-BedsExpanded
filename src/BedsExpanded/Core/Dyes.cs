using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace BedsExpanded.Core;

/// <summary>One of the game's eight dyes: its colour slot (1 to 8), the dye item, and its name as the packages carry it.</summary>
public sealed record Dye(int Slot, int Item, Phrase Name)
{
    /// <summary>The colour the dye shader draws, from <see cref="Paint.GameDyes"/>.</summary>
    public DyeColour Colour => Paint.GameDyes[Slot - 1];
}

/// <summary>
/// The coloured bed packages, made the way the game makes its coloured Wooden Beds (game 1.2.24510): for each dye a
/// recipe of the plain recipe's materials plus that dye, crafting a package of its own that unpacks into the same
/// bed, dyed. The game pairs a coloured recipe with its plain one by those materials, shows the dyes on the plain
/// recipe's card and unlocks a coloured recipe along with its plain one (<c>ConfigManager::EnsureDyedFurnitureMaps</c>,
/// <c>ToolTableManager::GetProductionCraftLockReason</c>). All four rows are copies of the
/// Wooden Bed's coloured rows of the same slot. A coloured recipe needs no level: the game asks for the plain one's.
/// </summary>
public static class Dyes
{
    public static readonly IReadOnlyList<Dye> All = new Dye[]
    {
        new(1, 20363, Texts.DyeColours.SageGreen),
        new(2, 20364, Texts.DyeColours.Terracotta),
        new(3, 20365, Texts.DyeColours.CreamYellow),
        new(4, 20366, Texts.DyeColours.DuskBlue),
        new(5, 20368, Texts.DyeColours.CherryBlossom),
        new(6, 20367, Texts.DyeColours.OatWhite),
        new(7, 20369, Texts.DyeColours.MistPurple),
        new(8, 20370, Texts.DyeColours.OchreRed),
    };

    public static bool IsDye(int item) => All.Any(dye => dye.Item == item);

    /// <summary>
    /// The ids of a bed's coloured rows for one dye: the package item 100 per slot above the plain one, the recipe
    /// the plain one's times ten plus the slot, and the action and effect 100000000 above the item, as the game numbers
    /// its own. The furniture is the plain bed's.
    /// </summary>
    public static RowIds Ids(RowIds plain, Dye dye)
    {
        var item = plain.Item + 100 * dye.Slot;

        return new RowIds(item, plain.Furniture, plain.Recipe * 10 + dye.Slot, 100000000 + item, 100000000 + item);
    }

    /// <summary>The Wooden Bed's coloured rows for this dye, which every bed's are copied from.</summary>
    public static RowIds StockIds(Dye dye)
    {
        var item = BedRows.WoodenDyedItem + dye.Slot - 1;

        return new RowIds(item, BedRows.Wooden.Furniture, BedRows.WoodenDyedRecipe + dye.Slot - 1, 100000000 + item, 100000000 + item);
    }

    /// <summary>The dye a coloured package of any bed is in, with that bed, or null for any other item.</summary>
    public static (BedKind Kind, Dye Dye)? OfPackage(int item, IReadOnlyList<BedKind> kinds)
    {
        foreach (var kind in kinds)
        foreach (var dye in All)
            if (Ids(kind.Ids, dye).Item == item) return (kind, dye);

        return null;
    }

    public static string IconFile(BedKind kind, Dye dye) => kind.IconFile.Replace(".png", $"_D{dye.Slot}.png");

    public static string WebIcon(BedKind kind, Dye dye) => "../../" + BedRows.WebIconFolder + "/" + IconFile(kind, dye);

    public static string Key(BedKind kind, Dye dye, string part) => kind.Key($"{part}_D{dye.Slot}");

    /// <summary>The names the coloured rows point at: "Sage Green Canopy Bed Package" and its unpack lines.</summary>
    public static IReadOnlyList<Text> Lines(BedKind kind, Dye dye)
    {
        var package = Texts.DyedPackage.With(dye.Name, kind.Title);

        return new[]
        {
            new Text(Key(kind, dye, "Package"), package),
            new Text(Key(kind, dye, "Unpack"), Texts.Unpack.With(package)),
            new Text(Key(kind, dye, "Unpacking"), Texts.Unpacking.With(package)),
        };
    }

    /// <summary>The four rows of one coloured package: its recipe, the package, and its unpack action and effect.</summary>
    public static IReadOnlyList<RowPlan> Rows(BedKind kind, Dye dye, IReadOnlyList<int> materials)
    {
        var ids = Ids(kind.Ids, dye);
        var stock = StockIds(dye);
        var lines = Lines(kind, dye);
        var recipe = materials.Append(dye.Item).ToArray();

        return new[]
        {
            new RowPlan(Table.Recipe, ids.Recipe, stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", lines[0].Key),
                new RowField("ShopName_Local", lines[0].Zh),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", recipe),
                new RowField("perfect_item_id", recipe),
            }),
            new RowPlan(Table.Item, ids.Item, stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", lines[0].Key),
                new RowField("ItemName_Local", lines[0].Zh),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", WebIcon(kind, dye)),
            }),
            new RowPlan(Table.Action, ids.Action, stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", lines[1].Key),
                new RowField("Name_Local", lines[1].Zh),
                new RowField("NameDoing", lines[2].Key),
                new RowField("NameDoing_Local", lines[2].Zh),
                new RowField("WebIcon", WebIcon(kind, dye)),
                new RowField("EffectConfigID", ids.Effect),
            }),
            new RowPlan(Table.Effect, ids.Effect, stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
        };
    }
}
