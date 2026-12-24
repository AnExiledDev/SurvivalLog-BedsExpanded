using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using HarmonyLib;
using BedsExpanded.Adapters;
using BedsExpanded.Core;

namespace BedsExpanded;

[BepInPlugin(Guid, "Beds Expanded", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.bedsexpanded";
    private const string Version = "0.2.2";

    /// <summary>Exiled's Toolkit: applies each setting as soon as it changes, and reads the game's singletons safely.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.33.0";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Beds Expanded, then load your save. Every package of the mod's beds becomes a Wooden Bed Package, in your bags, in storage, on the floor and anywhere else in the save, and the shops stop selling the beds. Beds you have placed or packed up are always saved as Wooden Beds, so they are already safe. Then save the game, quit, and remove BedsExpanded.dll. LogOutput.log lists what was changed. Turning this off again does not change the packages back.\n" +
            "移除新床扩展模组之前请先打开此项，然后读取存档。背包、储物、地上以及存档里其他地方的新床包裹都会变成实木床包裹，商店也不再出售新床。已摆放和已打包的新床本来就按实木床保存，不受影响。然后存档、退出游戏，再删除 BedsExpanded.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of its materials a bed gives back when you take it down, as a percent of its recipe. 50 is about half, like other furniture in the game. 0 gives nothing back and 100 gives back everything. The total is rounded down, but it is always at least one item unless this is 0. A bed whose Returns list is filled in gives back that list instead.\n" +
            "拆除新床时返还多少材料，按配方的百分比计。50 约为一半，和普通家具一样。0 什么都不返还，100 全部返还。总数向下取整，但只要不是 0，至少返还一件。填了 Returns 清单的床按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        foreach (var kind in BedRows.All) BindSettings(kind);

        // The Mod Manager asks right after it writes a value, before the live watch has copied it over, so read the
        // config itself.
        ModManagerAnswers.Settings = () => BedRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the bed packages into Wooden Bed Packages");
        });

        var tables = new BedTables(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);
        var iconPlaced = false;

        SavePatches.Apply(hooks);
        WakeMorale.Apply(hooks);
        TableWakes.Apply(hooks);
        ShopStock.Apply(hooks);
        BedModel.Apply(hooks, message => Log.LogInfo(message));

        BedTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        BedTicker.Check = now =>
        {
            if (!iconPlaced)
            {
                iconPlaced = true;
                BedIcon.Place();
            }

            BedIcon.Report(message => Log.LogInfo(message));

            tables.Tick(now);
            UninstallPrep.Tick(now);
        };
        AddComponent<BedTicker>();
        Log.LogInfo($"Beds Expanded {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>One section of settings per bed. Every one applies live: the bed's rows are rewritten when one changes.</summary>
    private void BindSettings(BedKind kind)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.Title.Zh;
        var defaults = kind.Defaults;
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var recovery = Config.Bind(section, "Recovery", defaults.Recovery, new ConfigDescription(
            $"How much Stamina sleeping or napping in the {name} gives, next to the plain Bed. 1 is the same as the plain Bed, 1.1 the Iron Single Bed and 1.25 the Wooden Bed. Applies from the next time you lie down.\n" +
            $"在{chinese}上睡觉或小睡恢复多少体力，以普通的床为准。1 和普通的床一样，1.1 是单人铁床，1.25 是实木床。下次躺下时生效。",
            new AcceptableValueRange<float>(0.5f, 5f)));
        var morale = kind.GivesMorale
            ? Config.Bind(section, "WakeMorale", defaults.WakeMorale, new ConfigDescription(
                $"How much Morale a full sleep in the {name} gives. You get it when the sleep runs its full 6 hours. Waking early or taking a nap gives none. 0 turns it off.\n" +
                $"在{chinese}上睡满一觉增加多少心态。要睡满 6 小时才有，提前醒来或小睡没有。0 表示关闭。",
                new AcceptableValueRange<float>(0f, 100f)))
            : null;
        var power = kind.IsHeated
            ? Config.Bind(section, "PowerCost", defaults.PowerCost, new ConfigDescription(
                $"Power the {name} draws while someone sleeps or naps in it. The rest of the time it draws nothing. The Electric Heater draws 8.\n" +
                $"{chinese}有人睡觉或小睡时的耗电量，没人用时不耗电。电暖器耗电 8。",
                new AcceptableValueRange<int>(0, 50)))
            : null;
        var heat = kind.IsHeated
            ? Config.Bind(section, "HeatOutput", defaults.HeatOutput, new ConfigDescription(
                $"How much the {name} warms its room while someone sleeps or naps in it and it has power. The Electric Heater gives 1 and the Air Conditioner 2. Heaters in the same room add up.\n" +
                $"{chinese}通电且有人睡觉或小睡时，为所在房间升温多少。电暖器是 1，空调是 2。同一房间的供暖效果会叠加。",
                new AcceptableValueRange<int>(0, 10)))
            : null;
        var materials = Config.Bind(section, BedChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a {name} Package takes, written as item id:count pairs split by commas. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, BedChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What a {name} gives back when you take it down, written like Materials. Left blank, it gives back the share of its materials set by ReturnPercent (under Dismantle). {MaterialList.NoItems} gives nothing back. A list gives back exactly what it names, and it can name any items. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. If the list cannot be read or names an item that does not exist, the bed gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料。写 {MaterialList.NoItems} 什么都不返还。写清单就照清单返还，可以是任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。清单无法读取或里面有不存在的物品时，会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={BedChoices.MaterialsKey}" }).ToArray<object>()));
        var level = Config.Bind(section, "CraftLevel", defaults.CraftLevel, new ConfigDescription(
            $"The Production level you need to craft the {name}. Its recipe shows at the workbench once you reach it.\n" +
            $"制作{chinese}需要的生产等级。达到后配方就会出现在工作台。",
            new AcceptableValueRange<int>(BedRows.LowestCraftLevel, BedRows.TopCraftLevel)));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the furniture shops ask for a {name} before the disaster. The Wooden Bed costs 80 there.\n" +
            $"灾难前家具店卖{chinese}的价格。实木床在那里卖 80。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many {name}s each furniture shop has for sale before the disaster. These are the shops that sell the Wooden Bed. 0 takes them off the shelves. If a shop already has more than this, its stock drops to this number. Beds you already bought stay yours.\n" +
            $"灾难前每家家具店有几张{chinese}出售，也就是出售实木床的那些商店。0 表示不卖。商店已有的存货比这个数多时，会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the bed.
        BedSettings Read() => new(recovery.Value, materials.Value, level.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, power?.Value ?? 0, heat?.Value ?? 0, morale?.Value ?? 0f, _returnPercent!.Value, returns.Value);

        _reads[kind] = Read;

        var watched = new ConfigEntryBase?[] { recovery, morale, power, heat, materials, returns, level, price, stock, _uninstallPrep, _returnPercent };

        LiveSettings.Watch(() =>
        {
            CurrentSettings.Set(kind, Read());
            TableWakes.Wake();
        }, watched.OfType<ConfigEntryBase>().ToArray());
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly System.Collections.Generic.Dictionary<BedKind, System.Func<BedSettings>> _reads = new();
}
