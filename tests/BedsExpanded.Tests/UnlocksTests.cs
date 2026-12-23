using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public class UnlocksTests
{
    private static readonly int[] Ours = { 970001, 970002 };

    [Fact]
    public void AShopGainsEachBedWithItsStockAndKeepsItsOwnGoods()
    {
        var shop = Unlocks.Shop(new[] { 20001, 20000 }, new[] { 3, 1 }, Ours, new[] { (970002, 2), (970001, 2) });

        Assert.Equal(new[] { 20001, 20000, 970002, 970001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 1, 2, 2 }, shop.Value.Counts);
    }

    [Fact]
    public void AShopListsOnlyTheBedsWithStock()
    {
        Assert.Equal(new[] { (970003, 1), (970001, 2) }, Unlocks.Stocked(new[] { (970003, 1), (970002, 0), (970001, 2) }));
    }

    [Fact]
    public void AShopAlreadyStockedAsSetIsLeftAlone()
    {
        Assert.Null(Unlocks.Shop(new[] { 20001, 970002 }, new[] { 3, 2 }, Ours, new[] { (970002, 2) }));
    }

    [Fact]
    public void ANewStockSettingReplacesTheBedsCount()
    {
        var shop = Unlocks.Shop(new[] { 970002, 20001 }, new[] { 2, 3 }, Ours, new[] { (970002, 5) });

        Assert.Equal(new[] { 20001, 970002 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 5 }, shop.Value.Counts);
    }

    [Fact]
    public void AStockOfNoneTakesTheBedOffTheShelves()
    {
        var shop = Unlocks.Shop(new[] { 20001, 970002 }, new[] { 3, 2 }, Ours, new[] { (970002, 0) });

        Assert.Equal(new[] { 20001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3 }, shop.Value.Counts);
    }

    // A live shop moves by the change in the setting, so beds already bought stay bought.
    [Theory]
    [InlineData(2, 2, 3, 3)]   // nothing bought: the shop fills to the new setting
    [InlineData(1, 2, 3, 2)]   // one bought: one more than before
    [InlineData(2, 2, 0, 0)]   // off the shelves
    [InlineData(0, 2, 1, 0)]   // sold out and lowered: never below none
    [InlineData(5, 2, 3, 3)]   // more than the setting somehow: never above a full shop
    public void ALiveShopsCountMovesByTheChangeInTheSetting(int current, int before, int after, int expected)
    {
        Assert.Equal(expected, Unlocks.NewStock(current, before, after));
    }
}
