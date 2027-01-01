using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace BedsExpanded.Core;

public enum Table
{
    Item,
    Furniture,
    Func,
    Recipe,
    Action,
    Effect,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A text key the rows point at, and the line written under it in each language.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record BedPlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The three beds and the table rows that make each one. The recipe, package, unpack action and furniture are copies of
/// the Wooden Bed's, so a bed fits the same spots and installs the same way. Each bed has Sleep and Nap buttons of its
/// own, copies of the Wooden Bed's, since the stamina a sleep gives is written in the effect behind the button.
/// </summary>
public static class BedRows
{
    public const string WebIconFolder = "Res/Mods/BedsExpanded";

    /// <summary>The game's Wooden Bed.</summary>
    public static readonly RowIds Wooden = new(Item: 14020, Furniture: 20001, Recipe: 320, Action: 100014020, Effect: 100014020);

    public const string WoodenPrefab = "P_DoubleBed_003_S1_M01";

    /// <summary>The Wooden Bed's first coloured package and recipe (Sage Green); the other seven follow, a dye slot each.</summary>
    public const int WoodenDyedItem = 14166;
    public const int WoodenDyedRecipe = 1065;

    /// <summary>The Wooden Bed's Sleep and Nap: the button, the action it starts and the action's effect.</summary>
    public static readonly (int Func, int Action, int Effect) WoodenSleep = (1708, 1904, 8009);
    public static readonly (int Func, int Action, int Effect) WoodenNap = (1709, 1905, 8010);

    /// <summary>
    /// What the plain Bed's effects give: stamina each half hour of a sleep, more at the end of a full one, and stamina
    /// each half hour of a nap. The game's better beds hold these times their recovery (Iron 1.1, Wooden 1.25).
    /// </summary>
    public const float SleepStamina = 5f;
    public const float FullSleepStamina = 10f;
    public const float NapStamina = 6f;

    /// <summary>
    /// The Production levels a recipe can ask for. A new game starts at 1, and the game never hides a level 1 recipe, so
    /// the lowest is 2.
    /// </summary>
    public const int LowestCraftLevel = 2;
    public const int TopCraftLevel = 5;

    /// <summary>The pre-disaster shops (Config_ShopFurniture) that sell the Wooden Bed.</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15, 16 };

    // The ids are far above the ones the game uses (1.2.24510: furniture 90291, recipe 1760) and clear of the 960000s the game
    // keeps for itself. The sleep ids are under 10000: the game runs only actions below that on game time.
    public static readonly BedKind Foam = new()
    {
        Title = Texts.Foam.Name,
        Description = Texts.Foam.Description,
        Part = "Foam",
        Ids = new RowIds(Item: 970001, Furniture: 970001, Recipe: 97001, Action: 100970001, Effect: 100970001),
        Sleep = 6970,
        Nap = 6971,
        ResName = "Mod_Bed_Foam",
        ModelFile = "MemoryFoamBed.glb",
        IconFile = "UI_Item_Icon_Bed_Foam.png",
        DyedMaterial = "Duvet",
        Defaults = new BedSettings(Recovery: 1.5f, Materials: "20377:2, 20373:1, 20103:4, 20214:3", CraftLevel: 5, ShopPrice: 240, ShopStock: 1),
    };

    public static readonly BedKind Heated = new()
    {
        Title = Texts.Heated.Name,
        Description = Texts.Heated.Description,
        Part = "Heated",
        Ids = new RowIds(Item: 970002, Furniture: 970002, Recipe: 97002, Action: 100970002, Effect: 100970002),
        Sleep = 6972,
        Nap = 6973,
        ResName = "Mod_Bed_Heated",
        ModelFile = "HeatedBed.glb",
        IconFile = "UI_Item_Icon_Bed_Heated.png",
        DyedMaterial = "Quilt",
        IsHeated = true,
        // The Electric Heater's power and heat.
        Defaults = new BedSettings(Recovery: 1.375f, Materials: "20361:3, 20214:2, 20210:2, 20372:1", CraftLevel: 4, ShopPrice: 160, ShopStock: 2, PowerCost: 8, HeatOutput: 1),
    };

    public static readonly BedKind Canopy = new()
    {
        Title = Texts.Canopy.Name,
        Description = Texts.Canopy.Description,
        Part = "Canopy",
        Ids = new RowIds(Item: 970003, Furniture: 970003, Recipe: 97003, Action: 100970003, Effect: 100970003),
        Sleep = 6974,
        Nap = 6975,
        ResName = "Mod_Bed_Canopy",
        ModelFile = "CanopyBed.glb",
        IconFile = "UI_Item_Icon_Bed_Canopy.png",
        DyedMaterial = "Curtain",
        GivesMorale = true,
        Defaults = new BedSettings(Recovery: 1.375f, Materials: "20106:4, 20376:2, 20361:1, 20214:3", CraftLevel: 3, ShopPrice: 140, ShopStock: 2, WakeMorale: 20f),
    };

    public static readonly IReadOnlyList<BedKind> All = new[] { Foam, Heated, Canopy };

    /// <summary>The bed whose Sleep button runs this effect, or null for any other effect. Naps are left out.</summary>
    public static BedKind? OfSleepEffect(int effect) => All.FirstOrDefault(kind => kind.Sleep == effect);

    /// <summary>
    /// Whether a furniture save is one of the beds, standing or packed, from its ids alone. The save hooks run for every
    /// furniture in the game, so they check this before reading the rest of the save. It says yes to exactly the saves
    /// <see cref="SaveTwin.ToStock"/> can change.
    /// </summary>
    public static bool HasBed(int agentConfigId, bool isBagFurniture, int bagFurnitureConfigId)
    {
        for (var i = 0; i < All.Count; i++)
        {
            var furniture = All[i].Ids.Furniture;

            if (agentConfigId == furniture || (isBagFurniture && bagFurnitureConfigId == furniture)) return true;
        }

        return false;
    }

    /// <summary>The key the game files a recipe under: its materials, sorted.</summary>
    public static string MaterialKey(IEnumerable<int> materials) => string.Join(",", materials.OrderBy(id => id));

    /// <param name="materials">The recipe's materials, each id once per piece.</param>
    /// <param name="settings">The recovery, power, heat, level and price to write.</param>
    /// <param name="givenBack">What taking it down gives back; when left out, the settings' Return percent share of the materials.</param>
    public static BedPlan Plan(BedKind kind, IReadOnlyList<int> materials, BedSettings settings, IReadOnlyList<int>? givenBack = null)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var name = kind.Key("Name");
        var des = kind.Key("Des");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        var lines = kind.Lines;

        string Zh(string key) => lines.First(line => line.Key == key).Zh;

        var rows = new List<RowPlan>
        {
            new RowPlan(Table.Recipe, ids.Recipe, kind.Stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", package),
                new RowField("ShopName_Local", Zh(package)),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", materials.ToArray()),
                new RowField("perfect_item_id", materials.ToArray()),
                // The Production level that shows it at the workbench and lets it be crafted.
                new RowField("show_level", settings.CraftLevel),
                new RowField("craft_level", settings.CraftLevel),
            }),
            new RowPlan(Table.Item, ids.Item, kind.Stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", package),
                new RowField("ItemName_Local", Zh(package)),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, kind.Stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", unpack),
                new RowField("Name_Local", Zh(unpack)),
                new RowField("NameDoing", unpacking),
                new RowField("NameDoing_Local", Zh(unpacking)),
                new RowField("EffectConfigID", ids.Effect),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Effect, ids.Effect, kind.Stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
            new RowPlan(Table.Furniture, ids.Furniture, kind.Stock.Furniture, new[]
            {
                new RowField("ID", ids.Furniture),
                new RowField("Name", name),
                new RowField("Name_Local", Zh(name)),
                new RowField("Des", des),
                new RowField("Des_Local", Zh(des)),
                new RowField("FurnitureFunc", new[] { kind.Sleep, kind.Nap }),
                // Only what the furniture card says; the effects below hold the stamina.
                new RowField("RestoreCoeff", settings.Recovery),
                new RowField("ResName", kind.ResName),
                new RowField("ICON", kind.WebIcon),
                new RowField("FurniturePrice", settings.ShopPrice),
                // What taking it down gives back. The copied row would give the Wooden Bed's parts.
                new RowField("RemoveGet", (givenBack ?? MaterialList.GivenBack(materials, settings.ReturnPercent)).ToArray()),
            }),
        };

        if (kind.IsHeated)
        {
            var furniture = rows.FindIndex(row => row.Table == Table.Furniture);

            rows[furniture] = rows[furniture] with
            {
                Fields = rows[furniture].Fields.Concat(new[]
                {
                    new RowField("IsElectrical", true),
                    new RowField("ElectricalType", 1),
                    // On only while someone uses it, like a computer: the game switches it on when a sleep or nap starts
                    // and off when it ends or is cut short.
                    new RowField("PowerMode", 1),
                    new RowField("PowerCost", settings.PowerCost),
                    new RowField("HeatOutput", settings.HeatOutput),
                }).ToArray(),
            };
        }

        rows.AddRange(Rest(kind.Sleep, WoodenSleep, new[]
        {
            new RowField("FloatValue0", SleepStamina * settings.Recovery),
            new RowField("FloatValue2", FullSleepStamina * settings.Recovery),
        }));
        rows.AddRange(Rest(kind.Nap, WoodenNap, new[] { new RowField("FloatValue0", NapStamina * settings.Recovery) }));

        return new BedPlan(rows, lines);
    }

    /// <summary>One way to rest in a bed: its button, the action the button starts and the action's effect, all under one id.</summary>
    private static IEnumerable<RowPlan> Rest(int id, (int Func, int Action, int Effect) stock, IReadOnlyList<RowField> stamina)
    {
        yield return new RowPlan(Table.Func, id, stock.Func, new[] { new RowField("ID", id), new RowField("ActionIds", new[] { id }) });
        yield return new RowPlan(Table.Action, id, stock.Action, new[] { new RowField("ID", id), new RowField("EffectConfigID", id) });
        yield return new RowPlan(Table.Effect, id, stock.Effect, stamina.Prepend(new RowField("ID", id)).ToArray());
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a bed missing its recipe or
    /// its Sleep button is worse than no bed, and a stock row at one of our ids must never be replaced.
    /// </summary>
    /// <param name="recipeUsing">The id of another recipe made of these materials in any order, or null.</param>
    public static List<string> Problems(BedPlan plan, Func<Table, int, Slot> slotAt, Func<IReadOnlyList<int>, int?> recipeUsing)
    {
        var problems = new List<string>();

        foreach (var row in plan.Rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");

            if (row.Fields.FirstOrDefault(field => field.Name == "MaterialList")?.Value is int[] materials && recipeUsing(materials) is int other)
                problems.Add($"Recipe {other} already uses the same materials, so only one of the two could be crafted");
        }

        return problems;
    }
}
