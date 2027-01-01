using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using BedsExpanded.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace BedsExpanded.Adapters;

/// <summary>
/// Saves each bed as the Wooden Bed it copies and turns it back on load (see <see cref="SaveTwin"/>). The furniture and
/// packed-furniture saves are hooked after they write their ids; the load is hooked where the game gathers a chapter's
/// saves before creating them; moving furniture between chapters clones a save without its name, so the clone gets the
/// marker back. AgentManager.SaveGame keeps the chapter's list from the last load when no agent is alive at all, and
/// that list holds the beds as loaded, so they are turned back into Wooden Beds there. Every target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "beds may not save as Wooden Beds";

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsBed), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(PowerManager), "SaveGame", postfix: nameof(SaveSwitchedOff), consequence: "a Heated Bed saved while someone sleeps in it may stay on after loading");
    }

    private static void SaveAsStock(AgentSave __0)
    {
        try
        {
            if (__0 == null) return;

            // This runs for every furniture on every save, so anything that is not a bed stops here, before the name
            // and the rest are read.
            if (!BedRows.HasBed(__0.AgentConfigId, __0.IsBagFurniture, __0.BagFurnitureConfigId)) return;

            var fields = Read(__0);

            if (SaveTwin.ToStock(ref fields, BedRows.All)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a bed as a Wooden Bed", ex);
        }
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already a Wooden Bed, so nothing changes. When SaveGame
    /// kept the list from the last load instead, its beds become Wooden Beds here.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a bed as a Wooden Bed", ex);
        }
    }

    private static void LoadAsBed(Il2CppAgentSaves __0)
    {
        try
        {
            if (__0 == null) return;

            var kinds = SaveTwin.Loadable(BedRows.All, BedTables.Skipped);

            for (var i = 0; i < __0.Count; i++)
            {
                var save = __0[i];

                if (save == null) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, kinds)) Write(save, fields);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a Wooden Bed back as our bed", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a bed through a chapter move", ex);
        }
    }

    /// <summary>
    /// The game saves which furniture is switched on, but not the sleep that switched the Heated Bed on. Loaded as it
    /// is, a bed saved in the middle of a sleep would stay on with nobody in it, so the save says it is off. The save
    /// holds its own copy of the list, so the bed in use now stays on.
    /// </summary>
    private static void SaveSwitchedOff(SaveChildData __0)
    {
        try
        {
            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;
            var states = __0?.Power?.ConsumerStates;

            if (agents == null || states == null) return;

            foreach (var kind in BedRows.All)
            {
                if (!kind.IsHeated || agents.GetFurnituresByConfigId(kind.Ids.Furniture) is not { } beds) continue;

                for (var i = 0; i < beds.Count; i++)
                    if (states.ContainsKey(beds[i].InstanceId)) states[beds[i].InstanceId] = false;
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving the Heated Bed switched off", ex);
        }
    }

    private static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        Name = save.Name,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.Name = fields.Name;
    }
}
