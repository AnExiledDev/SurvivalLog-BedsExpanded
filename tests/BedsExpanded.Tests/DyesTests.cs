using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

// The crafting card offers a colour only when a recipe of the plain recipe's materials plus one dye crafts a package of
// the same furniture, so each bed needs those rows, at ids nothing else uses, copied from the Wooden Bed of the same colour.
public class DyesTests
{
    private static readonly int[] Materials = { 20102, 20104, 20210, 20361 };

    private static Dictionary<string, object> Fields(RowPlan row) => row.Fields.ToDictionary(field => field.Name, field => field.Value);

    [Fact]
    public void EachColourRecipeIsThePlainMaterialsPlusItsOneDye()
    {
        foreach (var kind in BedRows.All)
        foreach (var dye in Dyes.All)
        {
            var recipe = Fields(Dyes.Rows(kind, dye, Materials).Single(row => row.Table == Table.Recipe));

            Assert.Equal(Materials.Append(dye.Item), (int[])recipe["MaterialList"]);
            Assert.Equal(new[] { Dyes.Ids(kind.Ids, dye).Item }, (int[])recipe["ProductID"]);
        }
    }

    [Fact]
    public void EachColourPackageUnpacksIntoThePlainBedThroughItsOwnAction()
    {
        foreach (var kind in BedRows.All)
        foreach (var dye in Dyes.All)
        {
            var ids = Dyes.Ids(kind.Ids, dye);
            var rows = Dyes.Rows(kind, dye, Materials);
            var item = Fields(rows.Single(row => row.Table == Table.Item));
            var action = Fields(rows.Single(row => row.Table == Table.Action));

            Assert.Equal(kind.Ids.Furniture, item["TargetFurnitureID"]);
            Assert.Equal(ids.Action, item["UseAction"]);
            Assert.Equal(ids.Effect, action["EffectConfigID"]);
            Assert.NotEqual(kind.Ids.Action, ids.Action);
        }
    }

    [Fact]
    public void NoTwoRowsShareAnIdAndNoneTakesAPlainBedsId()
    {
        var plain = BedRows.All.SelectMany(kind => new[] { (Table.Item, kind.Ids.Item), (Table.Recipe, kind.Ids.Recipe), (Table.Action, kind.Ids.Action), (Table.Effect, kind.Ids.Effect) });
        var dyed = BedRows.All.SelectMany(kind => Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, Materials).Select(row => (row.Table, row.Id)))).ToList();

        Assert.Equal(dyed.Count, dyed.Distinct().Count());
        Assert.Empty(dyed.Intersect(plain));
    }

    // From the Data Dump (game 1.2.24510): 14166 is the Sage Green Wooden Bed Package and 14173 the Ochre Red one, which
    // unpacks through action 100014173; recipes 1065 to 1072 make them.
    [Fact]
    public void TheRowsAreCopiedFromTheWoodenBedOfTheSameColour()
    {
        var sage = Dyes.StockIds(Dyes.All[0]);
        var ochre = Dyes.StockIds(Dyes.All[7]);

        Assert.Equal((14166, 1065), (sage.Item, sage.Recipe));
        Assert.Equal((14173, 1072, 100014173), (ochre.Item, ochre.Recipe, ochre.Action));
        Assert.Equal(20370, Dyes.All[7].Item);
    }

    [Fact]
    public void APackageIsNamedForItsColour()
    {
        var lines = Dyes.Lines(BedRows.Heated, Dyes.All[3]);

        Assert.Equal("Dusk Blue Heated Bed Package", lines[0].En);
        Assert.Equal("暮蓝电热床包裹", lines[0].Zh);
        Assert.Equal("Unpack Dusk Blue Heated Bed Package", lines[1].En);
        Assert.Equal("拆封 暮蓝电热床包裹", lines[1].Zh);
    }

    [Fact]
    public void AColourPackageIsFoundFromItsId()
    {
        var ids = Dyes.Ids(BedRows.Heated.Ids, Dyes.All[4]);

        Assert.Equal((BedRows.Heated, Dyes.All[4]), Dyes.OfPackage(ids.Item, BedRows.All));
        Assert.Null(Dyes.OfPackage(BedRows.Heated.Ids.Item, BedRows.All));
    }

    [Fact]
    public void UninstallTurnsAColourPackageIntoTheWoodenBedPackageOfThatColour()
    {
        Assert.Equal(14166, Uninstall.StockItem(Dyes.Ids(BedRows.Foam.Ids, Dyes.All[0]).Item, BedRows.All));
        Assert.Equal(14173, Uninstall.StockItem(Dyes.Ids(BedRows.Heated.Ids, Dyes.All[7]).Item, BedRows.All));
    }

    [Fact]
    public void ADyeInTheMaterialsSettingIsRefused()
    {
        var (materials, problem) = MaterialList.Choose("20102:2, 20366:1", BedRows.Heated, _ => true, _ => null, Array.Empty<(BedKind, IReadOnlyList<int>, bool)>());

        Assert.NotNull(problem);
        Assert.Equal(MaterialList.Standard(BedRows.Heated.Defaults.Materials), materials);
    }

    [Fact]
    public void NoBedsDefaultMaterialsHoldADye()
    {
        foreach (var kind in BedRows.All) Assert.DoesNotContain(MaterialList.Standard(kind.Defaults.Materials), Dyes.IsDye);
    }

    // The coloured icon is the plain one put through the dye shader: the duvet, quilt or curtains take the dye, and the rest of
    // the picture, and every pixel's transparency, stays as it was.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void AColourIconRecoloursOnlyTheCloth(string part)
    {
        var kind = BedRows.All.Single(kind => kind.Part == part);
        var plain = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconFile)));
        var marks = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconMaskFile)));
        var mask = marks.Rgba;
        var blue = Paint.DyedIcons(plain, marks, new[] { Dyes.All[3].Colour }).Single();
        int changed = 0, cloth = 0;

        for (var p = 0; p < plain.Width * plain.Height; p++)
        {
            Assert.Equal(plain.Rgba[p * 4 + 3], blue.Rgba[p * 4 + 3]);

            if (mask[p * 4] == 0)
            {
                Assert.Equal((plain.Rgba[p * 4], plain.Rgba[p * 4 + 1], plain.Rgba[p * 4 + 2]), (blue.Rgba[p * 4], blue.Rgba[p * 4 + 1], blue.Rgba[p * 4 + 2]));

                continue;
            }

            if (mask[p * 4] < 200 || plain.Rgba[p * 4 + 3] == 0) continue;

            cloth++;

            // Dusk Blue has more blue than red.
            if (blue.Rgba[p * 4 + 2] > blue.Rgba[p * 4]) changed++;
        }

        Assert.True(cloth > 1000, $"only {cloth} dyed pixels in the icon");
        Assert.True(changed > cloth * 9 / 10, $"{changed} of {cloth} dyed pixels turned blue");
    }

    [Fact]
    public void AnEncodedPictureDecodesToTheSamePixels()
    {
        var picture = new Picture(3, 2, Enumerable.Range(0, 24).Select(i => (byte)(i * 10)).ToArray());

        var back = Png.Decode(Png.Encode(picture));

        Assert.Equal((3, 2), (back.Width, back.Height));
        Assert.Equal(picture.Rgba, back.Rgba);
    }
}
