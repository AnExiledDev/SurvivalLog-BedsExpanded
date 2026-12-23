using System.IO.Compression;
using System.Numerics;
using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public class ModelFileTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    private static readonly IReadOnlyDictionary<string, Vector3> Movers = new Dictionary<string, Vector3> { ["Lights"] = Vector3.UnitY };

    private static readonly IReadOnlyDictionary<string, Model> Models = BedRows.All.ToDictionary(kind => kind.Part, kind => Glb.Read(Asset(kind.ModelFile), Movers));

    private static BedKind Kind(string part) => BedRows.All.Single(kind => kind.Part == part);

    // The glowing wire and vents are a part of their own, so the mod can hang them under the part the game shows and
    // hides with the power. The other two beds have nothing that glows.
    [Fact]
    public void OnlyTheHeatedBedGlowsAndItsGlowIsAPartOfItsOwn()
    {
        var heated = Models["Heated"];
        var lights = heated.Parts.Single(part => part.Name == "Lights");

        Assert.Equal(new[] { "Glow" }, lights.Meshes.Select(mesh => heated.Materials[mesh.Material].Name).Distinct());
        Assert.NotEqual(Vector3.Zero, heated.Materials.Single(m => m.Name == "Glow").Emissive);
        Assert.DoesNotContain(heated.Parts.Single(part => part.Name == Glb.BodyName).Meshes, mesh => heated.Materials[mesh.Material].Emissive != Vector3.Zero);
        Assert.All(new[] { "Foam", "Canopy" }, part =>
        {
            Assert.Equal(new[] { Glb.BodyName }, Models[part].Parts.Select(p => p.Name));
            Assert.All(Models[part].Materials, m => Assert.Equal(Vector3.Zero, m.Emissive));
        });
    }

    // The mod dyes the material a bed names, so a renamed one would leave the bed the same in every colour.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void TheClothThatTakesTheDyeIsInTheModelWithAPicture(string part)
    {
        var model = Models[part];
        var cloth = model.Materials.Single(m => m.Name == Kind(part).DyedMaterial);

        Assert.NotNull(cloth.Image);
        Assert.Contains(model.Parts.SelectMany(p => p.Meshes), mesh => model.Materials[mesh.Material] == cloth);
    }

    // The collider and the spots people lie on are the Wooden Bed's, whose mesh is 1.97 m by 3.01 m.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EachBedStandsOnTheGroundAndIsTheWoodenBedsSize(string part)
    {
        var (min, max) = Models[part].Bounds();
        var centre = (min + max) / 2f;

        Assert.InRange(min.Y, -0.01f, 0.01f);
        Assert.InRange(max.X - min.X, 1.9f, 2.1f);
        Assert.InRange(max.Z - min.Z, 2.85f, 3.1f);
        Assert.InRange(Math.Abs(centre.X), 0f, 0.05f);
        Assert.InRange(Math.Abs(centre.Z), 0f, 0.05f);
    }

    // The Wooden Bed's sleeper lies 0.7 m up with its head at one end. In the middle of the bed there has to be bedding
    // just under that, or the sleeper floats or sinks in.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void TheBeddingIsJustUnderWhereTheGameLaysTheSleeper(string part)
    {
        var top = Models[part].Parts.SelectMany(p => p.Meshes.SelectMany(mesh => mesh.Positions).Select(at => at + p.Pivot)).Where(at => Math.Abs(at.X) < 0.5f && Math.Abs(at.Z) < 0.4f && at.Y < 1.2f).Max(at => at.Y);

        Assert.InRange(top, 0.6f, 0.75f);
    }

    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EveryMeshIsWholeAndPointsAtARealMaterial(string part)
    {
        var model = Models[part];

        Assert.InRange(model.TriangleCount, 500, 11000);

        foreach (var mesh in model.Parts.SelectMany(p => p.Meshes))
        {
            Assert.InRange(mesh.Material, 0, model.Materials.Count - 1);
            Assert.Equal(mesh.Positions.Length, mesh.Normals.Length);
            Assert.Equal(mesh.Positions.Length, mesh.Uvs.Length);
            Assert.Equal(0, mesh.Triangles.Length % 3);
            Assert.All(mesh.Triangles, index => Assert.InRange(index, 0, mesh.Positions.Length - 1));
        }
    }

    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EveryTextureInTheModelDecodes(string part)
    {
        var model = Models[part];
        var textured = model.Materials.Where(material => material.Image != null).ToList();

        Assert.NotEmpty(textured);

        foreach (var material in textured)
        {
            var picture = Png.Decode(model.Images[material.Image!.Value]);

            Assert.Equal(picture.Width * picture.Height * 4, picture.Rgba.Length);
            Assert.True(picture.Width >= 16 && picture.Height >= 16);
        }
    }

    // The game's icons are 512 by 512, and the picture has to end before the edge or the bed looks cut off.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void TheIconIsFullSizeAndNothingIsCutOff(string part)
    {
        var icon = Png.Decode(Asset(Kind(part).IconFile));
        var mask = Png.Decode(Asset(Kind(part).IconMaskFile));

        Assert.Equal((512, 512), (icon.Width, icon.Height));
        Assert.Equal((512, 512), (mask.Width, mask.Height));

        for (var i = 0; i < 512; i++)
            Assert.All(new[] { i, 511 * 512 + i, i * 512, i * 512 + 511 }, p => Assert.Equal(0, icon.Rgba[p * 4 + 3]));
    }

    // Unity's axes mirror glTF's left to right, so a point on glTF's +X lands on Unity's -X.
    [Fact]
    public void ModelSpaceIsMirroredIntoUnitysHandedness()
    {
        Assert.Equal(new Vector3(-1, 2, 3), Glb.ToUnity(new Vector3(1, 2, 3)));
    }

    [Fact]
    public void ANonGlbFileIsRefused()
    {
        Assert.Throws<FormatException>(() => Glb.Read(new byte[40], Movers));
    }

    // A 3x2 picture whose rows use filters 1 (left), 2 (up), so the decoder must undo each against the right neighbour.
    [Fact]
    public void FilteredRowsDecodeToTheOriginalPixels()
    {
        var expected = new byte[]
        {
            10, 20, 30, 255, 15, 25, 35, 255, 20, 30, 40, 128,
            11, 21, 31, 255, 16, 26, 36, 254, 25, 35, 45, 120,
        };
        var raw = new List<byte> { 1 };

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[x] - (x >= 4 ? expected[x - 4] : 0)));

        raw.Add(2);

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[12 + x] - expected[x]));

        var picture = Png.Decode(MakePng(3, 2, raw.ToArray()));

        Assert.Equal(expected, picture.Rgba);
    }

    [Fact]
    public void AnInterlacedPngIsRefused()
    {
        var png = MakePng(1, 1, new byte[] { 0, 1, 2, 3, 4 }, interlace: 1);

        Assert.Throws<FormatException>(() => Png.Decode(png));
    }

    private static byte[] MakePng(int width, int height, byte[] filteredRows, byte interlace = 0)
    {
        using var file = new MemoryStream();

        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var header = new byte[13];

        BigEndian(header, 0, width);
        BigEndian(header, 4, height);
        header[8] = 8;
        header[9] = 6;
        header[12] = interlace;
        Chunk(file, "IHDR", header);

        using (var data = new MemoryStream())
        {
            using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(filteredRows);

            Chunk(file, "IDAT", data.ToArray());
        }

        Chunk(file, "IEND", Array.Empty<byte>());

        return file.ToArray();
    }

    // The decoder does not check chunk CRCs, so these are left zero.
    private static void Chunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];

        BigEndian(length, 0, data.Length);
        file.Write(length);
        file.Write(System.Text.Encoding.ASCII.GetBytes(type));
        file.Write(data);
        file.Write(new byte[4]);
    }

    private static void BigEndian(byte[] into, int at, int value)
    {
        into[at] = (byte)(value >> 24);
        into[at + 1] = (byte)(value >> 16);
        into[at + 2] = (byte)(value >> 8);
        into[at + 3] = (byte)value;
    }
}
