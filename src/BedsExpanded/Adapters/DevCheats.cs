using System.Collections.Generic;
using System.ComponentModel;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using BedsExpanded.Core;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using ExiledToolkit.Game;

namespace BedsExpanded.Adapters;

/// <summary>
/// Test buttons for Cheat Menu's Mod tests tab. Cheat Menu finds this class by its name, so neither mod needs the other.
/// Each method is one button: its DisplayName is the label and its Description the help, as "English\nChinese". What
/// it returns is shown in Cheat Menu's log.
/// </summary>
public static class DevCheats
{
    private const string NotInGame = "load a save first";

    [DisplayName("Show beds\n查看新床")]
    [Description("Shows each bed the mod adds as the game has it now: stamina from sleep and naps, power, heat, price, and whether you can craft it.\n显示游戏当前记录的每张新床：睡觉和小睡恢复的体力、耗电、供暖、价格，以及现在能不能制作。")]
    public static string ShowBeds()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = config?._Config_Furniture_Dict;
        var effects = config?._Config_Effect_Dict;
        var recipes = config?._Config_ProductionList_Dict;
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var tool = world?._ToolTableManager;
        var skills = world?._ProficiencyManager;

        if (furniture == null || effects == null || recipes == null || tool == null || skills == null) return NotInGame;

        var level = skills.GetLevel(ProficiencyType.Production);
        var lines = new List<string> { $"Production level {level}" };

        foreach (var kind in BedRows.All)
        {
            var ids = kind.Ids;

            if (!furniture.ContainsKey(ids.Furniture) || !effects.ContainsKey(kind.Sleep) || !effects.ContainsKey(kind.Nap) || !recipes.ContainsKey(ids.Recipe))
            {
                lines.Add($"{kind.Name}: not in the game's tables yet (furniture {ids.Furniture}, recipe {ids.Recipe})");

                continue;
            }

            var row = furniture[ids.Furniture];
            var sleep = effects[kind.Sleep];
            var needed = recipes[ids.Recipe].craft_level;
            var canCraft = level >= needed || tool._CraftUnlockedProductionIds_k__BackingField?.Contains(ids.Recipe) == true;
            var extras = (kind.IsHeated ? $", power {row.PowerCost}, heat {row.HeatOutput}" : "") + (kind.GivesMorale ? $", Morale {CurrentSettings.Of(kind).WakeMorale}" : "");

            lines.Add($"{kind.Name}: furniture {ids.Furniture}, sleep {sleep.FloatValue0} stamina each half hour and {sleep.FloatValue2} at the end, nap {effects[kind.Nap].FloatValue0}{extras}, price {row.FurniturePrice}, recipe {ids.Recipe} {(canCraft ? "can be crafted" : $"needs Production level {needed}")}");
        }

        return string.Join("\n", lines);
    }

    [DisplayName("Unlock all recipes now\n立即解锁所有配方")]
    [Description("Unlocks all three beds' recipes at the workbench now, whatever your Production level.\n不管生产等级多少，立即在工作台解锁三张新床的配方。")]
    public static string UnlockAllRecipes()
    {
        var tool = GameSingleton.Existing<BattleLogicWorld>()?._ToolTableManager;
        var recipes = GameSingleton.Existing<ConfigManager>()?._Config_ProductionList_Dict;

        if (tool == null || recipes == null) return NotInGame;

        var added = new List<string>();

        foreach (var kind in BedRows.All)
        {
            if (!recipes.ContainsKey(kind.Ids.Recipe)) return $"{kind.Name}: recipe {kind.Ids.Recipe} is not in the game's tables yet";
            if (tool._CraftUnlockedProductionIds_k__BackingField?.Contains(kind.Ids.Recipe) == true) continue;

            var ids = new Il2CppInts();

            ids.Add(kind.Ids.Recipe);
            tool.AddProductionCraftUnlocks(ids);
            added.Add(kind.Name);
        }

        return added.Count == 0 ? "all three recipes were already unlocked" : $"unlocked now: {string.Join(", ", added)}";
    }
}
