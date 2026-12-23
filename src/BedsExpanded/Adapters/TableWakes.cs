using System.Threading;
using GameCore.HotUpdate;
using ExiledToolkit.Game;

namespace BedsExpanded.Adapters;

/// <summary>
/// Wakes the table check when what it reads may have changed. ConfigManager.Initialize loads the tables and both
/// languages, then calls InitTowerWaveRewardTiers as its very last step. The list of dyeable furniture is built in
/// RebuildDyeableFurnitureIds. A setting change wakes the check too. If a hook cannot go in, the check wakes every
/// second instead. Both targets were checked in GameAssembly.dll: no relative jump or call in their first 14 bytes.
/// Never hook the MoveNext of an async method here: those are structs, the hook runs the game's code on a copy, and
/// the game then loads its tables over and over.
/// </summary>
internal static class TableWakes
{
    private static int _count;

    /// <summary>How many wakes there have been. Goes up from any thread.</summary>
    public static int Count => Volatile.Read(ref _count);

    public static bool IsPolling { get; private set; }

    public static void Wake() => Interlocked.Increment(ref _count);

    public static void Apply(PatchKit hooks)
    {
        const string consequence = "the beds' rows are checked every second instead";

        var isPlaced = hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "InitTowerWaveRewardTiers", postfix: nameof(AfterLoad), consequence: consequence);

        isPlaced &= hooks.Patch(typeof(TableWakes), typeof(ConfigManager), "RebuildDyeableFurnitureIds", postfix: nameof(AfterLoad), consequence: consequence);

        if (!isPlaced) IsPolling = true;
    }

    private static void AfterLoad() => Wake();
}
