using BedsExpanded.Core;
using Xunit;

namespace BedsExpanded.Tests;

public class PaintTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    private static readonly DyeColour DuskBlue = Paint.GameDyes[3];

    private static readonly IReadOnlyDictionary<string, System.Numerics.Vector3> Movers = new Dictionary<string, System.Numerics.Vector3> { ["Lights"] = System.Numerics.Vector3.UnitY };

    private static Picture Texture(BedKind kind)
    {
        var model = Glb.Read(Asset(kind.ModelFile), Movers);
        var found = model.Materials.Single(m => m.Name == kind.DyedMaterial);

        return Png.Decode(model.Images[found.Image!.Value]);
    }

    private static Picture Pixels(params (byte R, byte G, byte B, byte A)[] pixels) =>
        new(pixels.Length, 1, pixels.SelectMany(p => new[] { p.R, p.G, p.B, p.A }).ToArray());

    // What the game draws for a whole picture once it is dyed: our grey base and mask through the dye shader.
    private static Picture Dyed(Picture picture, DyeColour dye, Picture? marked = null)
    {
        var mask = marked ?? Paint.FullMask(picture);
        var greyBase = Paint.DyeBase(picture, mask);
        var rgba = (byte[])greyBase.Rgba.Clone();

        for (var p = 0; p < picture.Width * picture.Height; p++)
        {
            var (r, g, b) = Paint.Shaded(greyBase.Rgba[p * 4], greyBase.Rgba[p * 4 + 1], greyBase.Rgba[p * 4 + 2], mask.Rgba[p * 4], dye);

            (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2]) = (r, g, b);
        }

        return picture with { Rgba = rgba };
    }

    private static (double R, double G, double B) Average(Picture picture)
    {
        double r = 0, g = 0, b = 0;
        var n = 0;

        for (var p = 0; p < picture.Width * picture.Height; p++)
        {
            r += picture.Rgba[p * 4];
            g += picture.Rgba[p * 4 + 1];
            b += picture.Rgba[p * 4 + 2];
            n++;
        }

        return (r / n, g / n, b / n);
    }

    // The stock dyeable furniture's palettes hold eight dyes, and the game picks a variant by slot 1 to 8.
    [Fact]
    public void ThereIsOneColourForEachOfTheGamesEightDyes()
    {
        Assert.Equal(8, Paint.GameDyes.Count);
        Assert.Equal(8, Paint.GameDyes.Distinct().Count());
    }

    // A material that takes a dye is dyed all over, whatever its colours or transparency.
    [Fact]
    public void TheFullMaskIsWhiteAllOver()
    {
        var mask = Paint.FullMask(Pixels((203, 112, 47, 100), (0, 0, 0, 255)));

        Assert.Equal((2, 1), (mask.Width, mask.Height));
        Assert.All(mask.Rgba, value => Assert.Equal(255, value));
    }

    [Fact]
    public void AMaskOfAnotherSizeIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Paint.DyeBase(Pixels((1, 2, 3, 255)), Pixels((255, 255, 255, 255), (255, 255, 255, 255))));
    }

    // The dye shader's own formula: no mask leaves a pixel alone, and a mid grey (linear 0.5) shows the dye as it is.
    [Fact]
    public void TheShaderShowsTheDyeAtTwiceTheBasesBrightness()
    {
        Assert.Equal(((byte)203, (byte)112, (byte)47), Paint.Shaded(203, 112, 47, 0, DuskBlue));

        var (r, g, b) = Paint.Shaded(188, 188, 188, 255, DuskBlue);

        Assert.InRange(r, DuskBlue.R * 255 - 3, DuskBlue.R * 255 + 3);
        Assert.InRange(g, DuskBlue.G * 255 - 3, DuskBlue.G * 255 + 3);
        Assert.InRange(b, DuskBlue.B * 255 - 3, DuskBlue.B * 255 + 3);
    }

    // Dusk Blue is bluest, then green, then red, and each bed's cloth should show it about as bright as the dye is.
    [Theory]
    [InlineData("Foam")]
    [InlineData("Heated")]
    [InlineData("Canopy")]
    public void EachBedsClothTakesTheDyesColourAtAboutItsBrightness(string part)
    {
        var (r, g, b) = Average(Dyed(Texture(BedRows.All.Single(kind => kind.Part == part)), DuskBlue));

        Assert.True(b > g && g > r, $"average {r:F0}, {g:F0}, {b:F0}");
        Assert.InRange(b, DuskBlue.B * 255 * 0.8, DuskBlue.B * 255 * 1.05);
    }

    // Even cloth shows the dye at exactly the dye level: the grey is chosen for the shader's doubling, in linear light.
    [Fact]
    public void EvenClothShowsTheDyeAtTheDyeLevel()
    {
        static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Srgb(double c) => c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;

        var dyed = Dyed(Pixels((203, 112, 47, 255), (203, 112, 47, 255)), DuskBlue);
        var expected = Srgb(Paint.DyeLevel * Linear(DuskBlue.B)) * 255;

        Assert.InRange(dyed.Rgba[2], expected - 2, expected + 2);
    }

    [Fact]
    public void ShadingSurvivesTheDye()
    {
        var dyed = Dyed(Pixels((150, 80, 30, 255), (220, 125, 55, 255)), DuskBlue);

        Assert.True(dyed.Rgba[2] < dyed.Rgba[6], "the darker cloth should stay darker");
        Assert.True(dyed.Rgba[6] > dyed.Rgba[4], "the lighter cloth should be blue now");
    }

    // The grey base is grey: the dye shader takes only its brightness, so any colour left in it would be lost anyway.
    [Fact]
    public void TheClothInTheDyeBaseIsGrey()
    {
        var cloth = Pixels((150, 80, 30, 255), (220, 125, 55, 255));
        var greyBase = Paint.DyeBase(cloth, Paint.FullMask(cloth));

        Assert.Equal(greyBase.Rgba[0], greyBase.Rgba[1]);
        Assert.Equal(greyBase.Rgba[1], greyBase.Rgba[2]);
        Assert.True(greyBase.Rgba[0] < greyBase.Rgba[4], "the lighter cloth should be the lighter grey");
    }

    // The icon's mask is grey along the edge of the cloth; those pixels blend, so the edge stays soft.
    [Fact]
    public void APixelThatIsPartlyMarkedIsOnlyPartlyDyed()
    {
        var picture = Pixels((203, 112, 47, 255), (203, 112, 47, 255), (203, 112, 47, 255));
        var dyed = Dyed(picture, DuskBlue, Pixels((255, 255, 255, 255), (128, 128, 128, 255), (0, 0, 0, 255)));

        // Warmth is red less blue: above zero on the orange cloth, below zero once it is dusk blue.
        int Warmth(int p) => dyed.Rgba[p * 4] - dyed.Rgba[p * 4 + 2];

        Assert.True(Warmth(0) < Warmth(1) && Warmth(1) < Warmth(2), $"{Warmth(0)}, {Warmth(1)}, {Warmth(2)}");
        Assert.Equal(203 - 47, Warmth(2));
    }

    [Fact]
    public void WhatTheMaskLeavesOutAndAlphaStayAndTheSourceIsNotChanged()
    {
        var picture = Pixels((203, 112, 47, 200), (148, 153, 155, 255));
        var before = picture.Rgba.ToArray();
        var greyBase = Paint.DyeBase(picture, Pixels((255, 255, 255, 255), (0, 0, 0, 255)));

        Assert.Equal((2, 1), (greyBase.Width, greyBase.Height));
        Assert.Equal(200, greyBase.Rgba[3]);
        Assert.Equal(before, picture.Rgba);
        Assert.Equal(before.AsSpan(4, 4).ToArray(), greyBase.Rgba.AsSpan(4, 4).ToArray());
    }

    [Fact]
    public void AnEmptyMaskChangesNothing()
    {
        var picture = Pixels((148, 153, 155, 255), (65, 111, 157, 255));

        Assert.Equal(picture.Rgba, Dyed(picture, DuskBlue, Pixels((0, 0, 0, 255), (0, 0, 0, 255))).Rgba);
    }
}
