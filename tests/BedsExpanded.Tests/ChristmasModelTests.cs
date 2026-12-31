using Xunit;
using System.Numerics;
using ExiledToolkit.Core;
using BedsExpanded.Core;

namespace BedsExpanded.Tests;

/// <summary>
/// Each Christmas file says which meshes of the normal model it takes off and repaints, by name and size. A normal
/// model that changed without its Christmas file would lose its Christmas look in the game, so it fails here.
/// </summary>
public class ChristmasModelTests
{
    private const float Reach = 0.6f;

    public static TheoryData<string> Pieces => new() { "MemoryFoamBed", "HeatedBed", "CanopyBed" };

    [Theory]
    [MemberData(nameof(Pieces))]
    public void The_Christmas_file_fits_the_model_it_goes_on(string piece)
    {
        var parts = Normal(piece).Parts.Where(part => part.Meshes.Count > 0).ToList();
        var meshes = parts.SelectMany(part => part.Meshes.Select((mesh, i) => (Name: $"{part.Name}_{i}", Triangles: mesh.Triangles.Length / 3))).ToDictionary(mesh => mesh.Name, mesh => mesh.Triangles);
        var christmas = Christmas(piece);

        Assert.NotEmpty(christmas.Meshes);
        Assert.All(christmas.Removals, removal => Assert.Equal(removal.Triangles, meshes[removal.Mesh]));
        Assert.All(christmas.Repaints, repaint => Assert.Equal(repaint.Triangles, meshes[repaint.Mesh]));
        Assert.All(christmas.Meshes, mesh => Assert.Contains(mesh.Part, parts.Select(part => part.Name)));
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Christmas_decorations_sit_on_the_part_they_belong_to(string piece)
    {
        var parts = Normal(piece).Parts.ToDictionary(part => part.Name);

        Assert.All(Christmas(piece).Meshes, mesh =>
        {
            var points = parts[mesh.Part].Meshes.SelectMany(one => one.Positions).ToList();
            var low = points.Aggregate(Vector3.Min) - new Vector3(Reach);
            var high = points.Aggregate(Vector3.Max) + new Vector3(Reach);

            Assert.All(mesh.Positions, point => Assert.True(Vector3.Clamp(point, low, high) == point, $"{mesh.Part} has a point at {point}, outside {low} to {high}"));
        });
    }

    private static Model Normal(string piece) => Glb.Read(Asset(piece + ".glb"), new Dictionary<string, Vector3> { ["Lights"] = Vector3.UnitY });

    private static ChristmasFile Christmas(string piece) => ChristmasFile.Read(Asset(piece + "_Xmas.glb"));

    private static byte[] Asset(string file) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", file));
}
