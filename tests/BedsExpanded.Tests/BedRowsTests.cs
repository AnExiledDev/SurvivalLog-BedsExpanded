using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public class BedRowsTests
{
    private static BedKind Kind(string part) => BedRows.All.Single(kind => kind.Part == part);

    private static BedPlan Plan(BedKind kind) => BedRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults);

    /// <summary>The row for making or placing the bed, not one behind its Sleep or Nap button.</summary>
    private static RowPlan Row(BedPlan plan, Table table) => plan.Rows.Single(row => row.Table == table && row.Id != plan.Rows.First(r => r.Table == Table.Func).Id && row.Id != plan.Rows.Last(r => r.Table == Table.Func).Id);

    private static object Field(BedPlan plan, Table table, string name) => Row(plan, table).Fields.Single(field => field.Name == name).Value;

    /// <summary>A field of one of the rows behind the Sleep and Nap buttons, by the row's id.</summary>
    private static object Rest(BedPlan plan, Table table, int id, string name) => plan.Rows.Single(row => row.Table == table && row.Id == id).Fields.Single(field => field.Name == name).Value;

    // The game follows recipe -> package -> unpack action -> effect -> furniture, and furniture -> button -> action ->
    // effect for sleep and naps. One wrong link makes a recipe that crafts a Wooden Bed, or a bed that sleeps like one.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EveryLinkPointsAtTheBedsOwnRows(string part)
    {
        var plan = Plan(Kind(part));

        Assert.Equal(new[] { Row(plan, Table.Item).Id }, (int[])Field(plan, Table.Recipe, "ProductID"));
        Assert.Equal(Row(plan, Table.Furniture).Id, Field(plan, Table.Item, "TargetFurnitureID"));
        Assert.Equal(Row(plan, Table.Action).Id, Field(plan, Table.Item, "UseAction"));
        Assert.Equal(Row(plan, Table.Effect).Id, Field(plan, Table.Action, "EffectConfigID"));

        foreach (var id in new[] { Kind(part).Sleep, Kind(part).Nap })
        {
            Assert.Contains(id, (int[])Field(plan, Table.Furniture, "FurnitureFunc"));
            Assert.Equal(new[] { id }, (int[])Rest(plan, Table.Func, id, "ActionIds"));
            Assert.Equal(id, Rest(plan, Table.Action, id, "EffectConfigID"));
        }
    }

    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EachRowSetsItsOwnIdField(string part)
    {
        var plan = Plan(Kind(part));

        foreach (var row in plan.Rows) Assert.Equal(row.Id, row.Fields.Single(field => field.Name == "ID").Value);
    }

    // From the Data Dump (game 1.2.24510): the Wooden Bed is furniture 20001, package 14020 and recipe 320, and its
    // Sleep and Nap are buttons 1708 and 1709, actions 1904 and 1905, effects 8009 and 8010.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EachRowCopiesTheWoodenBedsUnderANewId(string part)
    {
        var kind = Kind(part);
        var copied = Plan(kind).Rows.ToDictionary(row => (row.Table, row.Id), row => row.CopyFrom);

        Assert.Equal(320, copied[(Table.Recipe, kind.Ids.Recipe)]);
        Assert.Equal(14020, copied[(Table.Item, kind.Ids.Item)]);
        Assert.Equal(20001, copied[(Table.Furniture, kind.Ids.Furniture)]);
        Assert.Equal((1708, 1904, 8009), (copied[(Table.Func, kind.Sleep)], copied[(Table.Action, kind.Sleep)], copied[(Table.Effect, kind.Sleep)]));
        Assert.Equal((1709, 1905, 8010), (copied[(Table.Func, kind.Nap)], copied[(Table.Action, kind.Nap)], copied[(Table.Effect, kind.Nap)]));
        Assert.All(Plan(kind).Rows, row => Assert.NotEqual(row.CopyFrom, row.Id));
    }

    // The game's Wooden Bed effects hold 6.25 a half hour, 12.5 at the end and 7.5 a half hour of a nap. A bed set to
    // its 1.25 has to give the same.
    [Theory]
    [InlineData(1f, 5f, 10f, 6f)]
    [InlineData(1.25f, 6.25f, 12.5f, 7.5f)]
    [InlineData(1.5f, 7.5f, 15f, 9f)]
    public void RecoveryScalesTheStaminaASleepAndANapGive(float recovery, float sleep, float full, float nap)
    {
        var kind = BedRows.Foam;
        var plan = BedRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults with { Recovery = recovery });

        Assert.Equal(sleep, Rest(plan, Table.Effect, kind.Sleep, "FloatValue0"));
        Assert.Equal(full, Rest(plan, Table.Effect, kind.Sleep, "FloatValue2"));
        Assert.Equal(nap, Rest(plan, Table.Effect, kind.Nap, "FloatValue0"));
        Assert.Equal(recovery, Field(plan, Table.Furniture, "RestoreCoeff"));
    }

    // The game runs only actions below 10000 on game time; a sleep above it would not pass the hours.
    [Fact]
    public void TheSleepActionsRunOnGameTime()
    {
        Assert.All(BedRows.All, kind => Assert.True(kind.Sleep < 10000 && kind.Nap < 10000));
    }

    [Fact]
    public void OnlyTheHeatedBedIsElectricalAndItRunsOnlyWhileInUse()
    {
        var kind = BedRows.Heated;
        var plan = BedRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults with { PowerCost = 5, HeatOutput = 2 });

        Assert.Equal((true, 5, 2), ((bool)Field(plan, Table.Furniture, "IsElectrical"), (int)Field(plan, Table.Furniture, "PowerCost"), (int)Field(plan, Table.Furniture, "HeatOutput")));
        // 1 is the game's mode for a computer or a treadmill: on while an action runs on it. No button switches it by hand.
        Assert.Equal(1, (int)Field(plan, Table.Furniture, "PowerMode"));
        Assert.Equal(new[] { kind.Sleep, kind.Nap }, (int[])Field(plan, Table.Furniture, "FurnitureFunc"));

        Assert.All(new[] { BedRows.Foam, BedRows.Canopy }, other =>
        {
            Assert.DoesNotContain(Row(Plan(other), Table.Furniture).Fields, field => field.Name is "IsElectrical" or "PowerMode" or "PowerCost" or "HeatOutput");
            Assert.Equal(new[] { other.Sleep, other.Nap }, (int[])Field(Plan(other), Table.Furniture, "FurnitureFunc"));
        });
    }

    [Fact]
    public void OnlyASleepButtonsEffectIsFoundAsASleep()
    {
        Assert.All(BedRows.All, kind =>
        {
            Assert.Equal(kind, BedRows.OfSleepEffect(kind.Sleep));
            Assert.Null(BedRows.OfSleepEffect(kind.Nap));
        });
        Assert.Null(BedRows.OfSleepEffect(8009));
    }

    [Fact]
    public void TheLevelAndPriceGoIntoTheRows()
    {
        var plan = BedRows.Plan(BedRows.Canopy, new[] { 20104 }, BedRows.Canopy.Defaults with { CraftLevel = 4, ShopPrice = 75 });

        Assert.Equal((4, 4), ((int)Field(plan, Table.Recipe, "show_level"), (int)Field(plan, Table.Recipe, "craft_level")));
        Assert.Equal(75, Field(plan, Table.Furniture, "FurniturePrice"));
    }

    // The Heated Bed draws and gives what the Electric Heater does, and its sleep and the Canopy Bed's are halfway between the Wooden Bed's 1.25 and the Memory Foam Bed's 1.5.
    [Fact]
    public void TheDefaultsAreAsDesigned()
    {
        Assert.Equal(new BedSettings(1.5f, "20377:2, 20373:1, 20103:4, 20214:3", 5, 240, 1), BedRows.Foam.Defaults);
        Assert.Equal(new BedSettings(1.375f, "20361:3, 20214:2, 20210:2, 20372:1", 4, 160, 2, PowerCost: 8, HeatOutput: 1), BedRows.Heated.Defaults);
        Assert.Equal(new BedSettings(1.375f, "20106:4, 20376:2, 20361:1, 20214:3", 3, 140, 2, WakeMorale: 20f), BedRows.Canopy.Defaults);
        Assert.All(BedRows.All, kind => Assert.InRange(kind.Defaults.CraftLevel, BedRows.LowestCraftLevel, BedRows.TopCraftLevel));
    }

    [Fact]
    public void TheMaterialsAreTheOnesGiven()
    {
        var plan = BedRows.Plan(BedRows.Foam, new[] { 20102, 20104, 20104 }, BedRows.Foam.Defaults);

        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "MaterialList"));
        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "perfect_item_id"));
    }

    // The game's recipe for the Wooden Bed, as recipe 320 lists it in 1.2.24510. Two recipes with one key are filed as
    // one, and only one of them shows at the workbench.
    private static readonly int[] WoodenMaterials = { 20361, 20361, 20361, 20214, 20106, 20106 };

    [Fact]
    public void NoDefaultRecipeIsFiledUnderAnotherOnesKey()
    {
        var keys = BedRows.All.Select(kind => BedRows.MaterialKey(MaterialList.Standard(kind.Defaults.Materials))).Append(BedRows.MaterialKey(WoodenMaterials)).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void NoTwoBedsShareAnIdInAnyTable()
    {
        var rows = BedRows.All.SelectMany(kind => Plan(kind).Rows).Select(row => (row.Table, row.Id)).ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
    }

    // GetLocalTxt shows the key itself when it is missing, and the _Local fields hold the Chinese text directly.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EveryTextKeyHasEnglishAndChineseAndEachLocalFieldMatchesItsKey(string part)
    {
        var plan = Plan(Kind(part));
        var texts = plan.Lines.ToDictionary(text => text.Key);

        foreach (var row in plan.Rows)
        {
            foreach (var field in row.Fields.Where(field => field.Name.EndsWith("_Local")))
            {
                var key = (string)row.Fields.Single(other => other.Name == field.Name[..^"_Local".Length]).Value;

                Assert.True(texts.ContainsKey(key), $"{row.Table}.{field.Name}: no text for {key}");
                Assert.Equal(texts[key].Zh, field.Value);
            }
        }

        Assert.All(plan.Lines, text =>
        {
            Assert.False(string.IsNullOrWhiteSpace(text.En));
            Assert.False(string.IsNullOrWhiteSpace(text.Zh));
        });
    }

    [Fact]
    public void NoTextKeyIsUsedTwice()
    {
        var keys = BedRows.All.SelectMany(kind => kind.Lines).Select(text => text.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    // The web UI finds the furniture's and the package's icon at the path the rows give, next to the game's folders.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void TheIconPathIsTheModsFolder(string part)
    {
        var kind = Kind(part);
        var plan = Plan(kind);

        Assert.Equal("../../Res/Mods/BedsExpanded/" + kind.IconFile, Field(plan, Table.Furniture, "ICON"));
        Assert.Equal(kind.WebIcon, Field(plan, Table.Item, "WebIcon"));
        Assert.Equal(kind.WebIcon, Field(plan, Table.Action, "WebIcon"));
    }

    [Fact]
    public void AnEmptyGameWithAllStockRowsHasNoProblems()
    {
        var kind = BedRows.Heated;

        Assert.Empty(BedRows.Problems(Plan(kind), (table, id) => IsStock(kind, table, id) ? Slot.Stock : Slot.Empty, NoOtherRecipe));
    }

    [Fact]
    public void RowsWeWroteEarlierCanBeWrittenAgain()
    {
        var kind = BedRows.Foam;

        Assert.Empty(BedRows.Problems(Plan(kind), (table, id) => IsStock(kind, table, id) ? Slot.Stock : Slot.Ours, NoOtherRecipe));
    }

    [Fact]
    public void AGameRowAtOneOfOurIdsStopsTheWholeBed()
    {
        var kind = BedRows.Heated;
        var problems = BedRows.Problems(Plan(kind), (table, id) => IsStock(kind, table, id) || (table == Table.Func && id == kind.Sleep) ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { $"Func {kind.Sleep} is already used by the game" }, problems);
    }

    [Fact]
    public void AMissingWoodenBedSleepButtonIsReported()
    {
        var kind = BedRows.Foam;
        var problems = BedRows.Problems(Plan(kind), (table, id) => table == Table.Func && id == 1708 ? Slot.Empty : IsStock(kind, table, id) ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { "Func 1708, the row to copy, is missing" }, problems);
    }

    [Fact]
    public void AnotherRecipeWithTheSameMaterialsStopsTheWholeBed()
    {
        var kind = BedRows.Heated;
        var ours = BedRows.MaterialKey(MaterialList.Standard(kind.Defaults.Materials));
        var problems = BedRows.Problems(Plan(kind), (table, id) => IsStock(kind, table, id) ? Slot.Stock : Slot.Empty, materials => BedRows.MaterialKey(materials) == ours ? 555 : null);

        Assert.Equal(new[] { "Recipe 555 already uses the same materials, so only one of the two could be crafted" }, problems);
    }

    // Taking a bed down gives back about half of what it was made from, like the game's furniture, so the
    // Wooden Bed's leftovers never come out of ours.
    [Fact]
    public void TakingABedDownGivesBackHalfOfItsOwnMaterials()
    {
        var plan = BedRows.Plan(BedRows.Foam, new[] { 20102, 20102, 20102, 20104, 20210, 20210 }, BedRows.Foam.Defaults);

        Assert.Equal(new[] { 20102, 20102, 20210 }, (int[])Field(plan, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void TakingABedDownGivesBackWhatItIsHandedOrTheSetShare()
    {
        var materials = new[] { 20102, 20102, 20102, 20104, 20210, 20210 };
        var all = BedRows.Plan(BedRows.Foam, materials, BedRows.Foam.Defaults with { ReturnPercent = 100 });
        var listed = BedRows.Plan(BedRows.Foam, materials, BedRows.Foam.Defaults, new[] { 20312, 20312 });

        Assert.Equal(materials, (int[])Field(all, Table.Furniture, "RemoveGet"));
        Assert.Equal(new[] { 20312, 20312 }, (int[])Field(listed, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void MaterialKeyIgnoresOrderButNotCount()
    {
        Assert.Equal(BedRows.MaterialKey(new[] { 3, 1, 2, 1 }), BedRows.MaterialKey(new[] { 1, 1, 2, 3 }));
        Assert.NotEqual(BedRows.MaterialKey(new[] { 1, 2 }), BedRows.MaterialKey(new[] { 1, 2, 2 }));
    }

    private static int? NoOtherRecipe(IReadOnlyList<int> materials) => null;

    private static bool IsStock(BedKind kind, Table table, int id) => Plan(kind).Rows.Any(row => row.Table == table && row.CopyFrom == id);
}
