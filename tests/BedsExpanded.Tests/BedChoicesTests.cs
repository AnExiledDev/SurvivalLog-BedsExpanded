using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

/// <summary>
/// The beds' materials and returns are settled once for the table rows and the Mod Manager's questions alike, so
/// what the Mods screen says about a list is what the game then does with it.
/// </summary>
public class BedChoicesTests
{
    private static bool AnyItem(int id) => true;

    private static int? NoStockRecipe(IReadOnlyList<int> materials) => null;

    /// <summary>The settings in the order of BedRows.All (Foam, Heated, Canopy), each from its defaults with changes.</summary>
    private static List<BedSettings> Settings(Func<BedKind, BedSettings, BedSettings>? change = null) =>
        BedRows.All.Select(kind => change == null ? kind.Defaults : change(kind, kind.Defaults)).ToList();

    [Fact]
    public void WithTheDefaultsEveryListCanBeUsedAndABlankReturnsGivesBackHalf()
    {
        var choices = BedChoices.Of(Settings(), AnyItem, NoStockRecipe);

        Assert.All(new[] { "FoamBed", "HeatedBed", "CanopyBed" }, section =>
        {
            Assert.Equal("", BedChoices.Problem(choices, section, "Materials", false));
            Assert.Equal("", BedChoices.Problem(choices, section, "Returns", false));
        });
        Assert.Equal("20361:2,20214:1,20210:1", BedChoices.Blank(choices, "HeatedBed", "Returns"));
        Assert.Equal(MaterialList.Standard("20361:2, 20214:1, 20210:1"), choices[1].Back);
        Assert.Equal("Follows Return percent: 50% of the materials.", BedChoices.BlankNote(choices, "HeatedBed", "Returns", false));
        Assert.Equal("按「Return percent」返还材料的 50%。", BedChoices.BlankNote(choices, "HeatedBed", "Returns", true));
    }

    [Fact]
    public void TheBlankReturnsFollowsTheReturnPercent()
    {
        var choices = BedChoices.Of(Settings((kind, s) => s with { ReturnPercent = 100 }), AnyItem, NoStockRecipe);

        Assert.Equal("20361:3,20214:2,20210:2,20372:1", BedChoices.Blank(choices, "HeatedBed", "Returns"));
        Assert.StartsWith("Follows Return percent: 100%", BedChoices.BlankNote(choices, "HeatedBed", "Returns", false));
    }

    // Foam comes before Heated, so Heated's default is kept for it.
    [Fact]
    public void ABedCannotTakeTheLaterBedsDefaultAndTheScreenSaysWhich()
    {
        var clash = BedChoices.Of(Settings((kind, s) => kind == BedRows.Foam ? s with { Materials = BedRows.Heated.Defaults.Materials } : s), AnyItem, NoStockRecipe);

        Assert.StartsWith("These are the Heated Bed's default materials", BedChoices.Problem(clash, "FoamBed", "Materials", false));
        Assert.StartsWith("这是电热床的默认材料", BedChoices.Problem(clash, "FoamBed", "Materials", true));
        Assert.Equal(MaterialList.Standard(BedRows.Foam.Defaults.Materials), clash[0].Materials);
    }

    [Fact]
    public void ABedThatTakesTheSameMaterialsAsAnEarlierOneIsToldWhich()
    {
        var choices = BedChoices.Of(Settings((kind, s) => kind == BedRows.Foam ? s with { Materials = "20102:2" } : kind == BedRows.Heated ? s with { Materials = "20102:2" } : s), AnyItem, NoStockRecipe);

        Assert.Equal("", BedChoices.Problem(choices, "FoamBed", "Materials", false));
        Assert.StartsWith("The Memory Foam Bed already takes exactly these materials.", BedChoices.Problem(choices, "HeatedBed", "Materials", false));
    }

    // What a blank Returns gives back follows the materials the bed really uses, its default when its own fail.
    [Fact]
    public void ABlankReturnsFollowsTheMaterialsInUse()
    {
        var choices = BedChoices.Of(Settings((kind, s) => kind == BedRows.Foam ? s with { Materials = "20312:4" } : kind == BedRows.Heated ? s with { Materials = "99999:2" } : s), id => id != 99999, NoStockRecipe);

        Assert.Equal("20312:2", BedChoices.Blank(choices, "FoamBed", "Returns"));
        Assert.Equal(new[] { 20312, 20312 }, choices[0].Back);
        Assert.Equal("20361:2,20214:1,20210:1", BedChoices.Blank(choices, "HeatedBed", "Returns"));
        Assert.StartsWith("The game has no item 99999,", BedChoices.Problem(choices, "HeatedBed", "Materials", false));
    }

    [Fact]
    public void AReturnsListSetByHandIsWhatComesBack()
    {
        var choices = BedChoices.Of(Settings((kind, s) => kind == BedRows.Foam ? s with { Returns = "20312:2" } : s with { Returns = "none" }), AnyItem, NoStockRecipe);

        Assert.Equal(new[] { 20312, 20312 }, choices[0].Back);
        Assert.Empty(choices[1].Back);
        Assert.Equal("", BedChoices.Problem(choices, "FoamBed", "Returns", false));
        Assert.Equal("20377:1,20373:1,20103:2,20214:1", BedChoices.Blank(choices, "FoamBed", "Returns"));
    }

    [Fact]
    public void AReturnsListTheGameCannotUseIsExplainedOnTheScreen()
    {
        var choices = BedChoices.Of(Settings((kind, s) => kind == BedRows.Foam ? s with { Returns = "99999:1" } : s), id => id != 99999, NoStockRecipe);

        Assert.StartsWith("The game has no item 99999, so taking the bed down gives back", BedChoices.Problem(choices, "FoamBed", "Returns", false));
        Assert.Equal(MaterialList.Standard("20377:1, 20373:1, 20103:2, 20214:1"), choices[0].Back);
    }

    [Fact]
    public void OtherSettingsGetNoAnswer()
    {
        var choices = BedChoices.Of(Settings((kind, s) => s with { Materials = "" }), AnyItem, NoStockRecipe);

        Assert.Equal("", BedChoices.Problem(choices, "FoamBed", "PowerCost", false));
        Assert.Equal("", BedChoices.Problem(choices, "Dismantle", "ReturnPercent", false));
        Assert.Equal("", BedChoices.Blank(choices, "FoamBed", "Materials"));
        Assert.Equal("", BedChoices.BlankNote(choices, "FoamBed", "Materials", false));
        Assert.NotEqual("", BedChoices.Problem(choices, "FoamBed", "Materials", false));
    }
}
