using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public class SaveTwinTests
{
    private static readonly IReadOnlyList<BedKind> Kinds = BedRows.All;

    private static BedKind Kind(string part) => BedRows.All.Single(kind => kind.Part == part);

    private static SaveTwin.Fields Placed(BedKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // Without the mod the game must find an id it knows, or the save does not load.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void APlacedBedIsSavedAsAWoodenBedAndComesBackAsItself(string part)
    {
        var kind = Kind(part);
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(20001, save.AgentConfigId);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void APackedBedSwapsItsPackedIdToo(string part)
    {
        var kind = Kind(part);
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, 20001), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // All three are saved as the same Wooden Bed, so the marker alone says which one comes back.
    [Fact]
    public void NoMarkerIsReadAsAnotherBeds()
    {
        foreach (var kinds in new[] { Kinds, Kinds.Reverse().ToList() })
        foreach (var kind in Kinds)
        {
            var save = new SaveTwin.Fields { AgentConfigId = 20001, Name = kind.SaveMarker + "a" };

            Assert.True(SaveTwin.FromStock(ref save, kinds));
            Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        }
    }

    // A real Wooden Bed has no marker, so loading must never turn it into one of ours.
    [Fact]
    public void ARealWoodenBedStaysAWoodenBed()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 20001 };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(20001, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = BedRows.Heated;
        var save = new SaveTwin.Fields { AgentConfigId = 20001, IsBagFurniture = true, BagFurnitureConfigId = 20001, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((20001, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        save = new SaveTwin.Fields { AgentConfigId = 20001, IsBagFurniture = true, BagFurnitureConfigId = 20001, Name = kind.SaveMarker + "a" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Ids.Furniture, 20001), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(BedRows.Heated);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((BedRows.Heated.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 60009, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(60009, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // A bed whose rows could not be added has no furniture row, and a save holding its id would not load.
    [Fact]
    public void ABedTheGameHasNoRowsForLoadsAsAWoodenBed()
    {
        var skipped = Kind("Canopy");
        var save = Placed(skipped);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.False(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { skipped })));
        Assert.Equal(20001, save.AgentConfigId);
    }

    [Fact]
    public void OneSkippedBedLeavesTheOthersLoading()
    {
        var kind = Kind("Foam");
        var save = Placed(kind);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.True(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { Kind("Canopy") })));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
    }
}
