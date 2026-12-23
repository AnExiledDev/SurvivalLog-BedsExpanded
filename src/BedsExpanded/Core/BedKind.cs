using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace BedsExpanded.Core;

/// <summary>The ids of one bed's rows for making and placing it: the recipe crafts the package item, whose unpack action and effect place the furniture.</summary>
public sealed record RowIds(int Item, int Furniture, int Recipe, int Action, int Effect);

/// <summary>
/// What the player sets for one bed. Recovery is how much stamina sleep gives next to the plain Bed (1.25 is the
/// Wooden Bed). PowerCost and HeatOutput count only for a bed that runs on power, WakeMorale only for one that gives it.
/// Materials is written as id:count pairs, "20102:1, 20104:1". Returns is what taking the bed down gives back, written
/// the same way: blank gives back ReturnPercent of the materials, "none" nothing.
/// </summary>
public sealed record BedSettings(float Recovery, string Materials, int CraftLevel, int ShopPrice, int ShopStock, int PowerCost = 0, int HeatOutput = 0, float WakeMorale = 0f, int ReturnPercent = MaterialList.DefaultReturnPercent, string Returns = "");

/// <summary>One bed the mod adds: its own ids, model and text, and the settings it starts with. Everything else is the Wooden Bed's.</summary>
public sealed record BedKind
{
    public Phrase Title { get; init; }

    public Phrase Description { get; init; }

    /// <summary>The English name, for the log.</summary>
    public string Name => Title.En;

    /// <summary>"Foam", "Heated" or "Canopy": the middle of each text key, BedsExpanded_Foam_Name.</summary>
    public string Part { get; init; } = "";

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0);

    /// <summary>The id of its Sleep button, and of the action and effect behind it: the same number in all three tables.</summary>
    public int Sleep { get; init; }

    /// <summary>The same for its Nap button.</summary>
    public int Nap { get; init; }

    /// <summary>The Wooden Bed: the rows ours are copied from, and the ids a save writes in place of ours.</summary>
    public RowIds Stock => BedRows.Wooden;

    /// <summary>The prefab name the furniture row gives. The game has no such prefab: the mod builds it.</summary>
    public string ResName { get; init; } = "";

    /// <summary>The Wooden Bed's prefab, which the model is built on.</summary>
    public string StockPrefab => BedRows.WoodenPrefab;

    public string ModelFile { get; init; } = "";

    public string IconFile { get; init; } = "";

    /// <summary>The same picture as the icon, white where the bed takes a dye and black elsewhere.</summary>
    public string IconMaskFile => IconFile.Replace(".png", "_Dye.png");

    /// <summary>The model's material that takes a dye.</summary>
    public string DyedMaterial { get; init; } = "";


    /// <summary>Runs on power, and warms its room while someone sleeps in it.</summary>
    public bool IsHeated { get; init; }

    /// <summary>Gives Morale after a full sleep.</summary>
    public bool GivesMorale { get; init; }

    /// <summary>What the save's name field starts with while this bed is saved as a Wooden Bed.</summary>
    public string SaveMarker => $"{SaveTwin.MarkerStart}.{Part}:";

    public BedSettings Defaults { get; init; } = new(1f, "", 0, 0, 0);

    /// <summary>Where the web UI finds the icon, written the way the game writes its own (from a page two folders below WebUI).</summary>
    public string WebIcon => "../../" + BedRows.WebIconFolder + "/" + IconFile;

    public string Key(string part) => $"BedsExpanded_{Part}_{part}";

    /// <summary>Its section of the settings: FoamBed, HeatedBed or CanopyBed.</summary>
    public string Section => Part + "Bed";

    /// <summary>The names and descriptions its rows point at, under their text keys.</summary>
    public IReadOnlyList<Text> Lines
    {
        get
        {
            var package = Texts.Package.With(Title);

            return new[]
            {
                new Text(Key("Package"), package),
                new Text(Key("Name"), Title),
                new Text(Key("Des"), Description),
                new Text(Key("Unpack"), Texts.Unpack.With(package)),
                new Text(Key("Unpacking"), Texts.Unpacking.With(package)),
            };
        }
    }
}
