using ExiledToolkit.Kit;
using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public sealed class TextsTests
{
    // A line with its Chinese missing, or a {0} only one language has, shows the player a broken sentence.
    [Fact]
    public void EveryLineHasBothLanguagesWithTheSameSlots()
    {
        Assert.NotEmpty(TextsCheck.Collect(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Texts)));
    }

    // The package and unpack lines are built from the bed's name, so each language has to get its own name.
    [Fact]
    public void APackageAndItsUnpackLinesNameTheBedInEachLanguage()
    {
        var lines = BedRows.Foam.Lines.ToDictionary(line => line.Key);

        Assert.Equal("Memory Foam Bed Package", lines["BedsExpanded_Foam_Package"].En);
        Assert.Equal("记忆棉床包裹", lines["BedsExpanded_Foam_Package"].Zh);
        Assert.Equal("Unpack Memory Foam Bed Package", lines["BedsExpanded_Foam_Unpack"].En);
        Assert.Equal("拆封 记忆棉床包裹", lines["BedsExpanded_Foam_Unpack"].Zh);
        Assert.Equal("Unpacking Memory Foam Bed Package...", lines["BedsExpanded_Foam_Unpacking"].En);
        Assert.Equal("拆封 记忆棉床包裹中…", lines["BedsExpanded_Foam_Unpacking"].Zh);
    }

    // The Chinese note on a list that can't be read says what is wrong with it, like the English one.
    [Fact]
    public void AnUnreadableListSaysWhyInEachLanguage()
    {
        var (_, problem) = MaterialList.Choose("20102", BedRows.Foam, _ => true, _ => null, Array.Empty<(BedKind, IReadOnlyList<int>, bool)>());

        Assert.Equal("The list cannot be read ('20102' is not written as item id:count), so the bed keeps its default materials.", problem!.Reason.En);
        Assert.Equal("这份清单无法读取（「20102」没有写成「物品编号:数量」），这张床会改用默认材料。", problem.Reason.Zh);
    }
}
