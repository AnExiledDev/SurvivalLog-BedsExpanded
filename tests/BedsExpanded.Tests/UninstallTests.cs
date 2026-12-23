using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every bed id into the Wooden Bed's
// and leave everything else alone (the game's beds most of all).
public class UninstallTests
{
    [Fact]
    public void EachBedBecomesAWoodenBed()
    {
        Assert.All(BedRows.All, kind =>
        {
            Assert.Equal(20001, Uninstall.StockFurniture(kind.Ids.Furniture, BedRows.All));
            Assert.Equal(14020, Uninstall.StockItem(kind.Ids.Item, BedRows.All));
        });
    }

    [Theory]
    [InlineData(20000)]
    [InlineData(20001)]
    [InlineData(14019)]
    [InlineData(0)]
    public void AnythingElseIsLeftAlone(int id)
    {
        Assert.Null(Uninstall.StockItem(id, BedRows.All));
        Assert.Null(Uninstall.StockFurniture(id, BedRows.All));
    }

    [Fact]
    public void BoughtBedsAreRecordedAsWoodenBeds()
    {
        var records = new Dictionary<int, int>
        {
            [20001] = 4,
            [BedRows.Heated.Ids.Furniture] = 2,
            [20000] = 1,
            [BedRows.Foam.Ids.Furniture] = 0,
            [BedRows.Canopy.Ids.Furniture] = 1,
        };

        var moves = Uninstall.LedgerMoves(records, BedRows.All);

        Assert.Equal(new[] { (BedRows.Heated.Ids.Furniture, 20001, 2), (BedRows.Canopy.Ids.Furniture, 20001, 1) }, moves);
    }
}
