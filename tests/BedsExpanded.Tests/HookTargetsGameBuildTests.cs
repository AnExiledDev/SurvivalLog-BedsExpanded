using Xunit;

namespace BedsExpanded.Tests;

/// <summary>
/// Every hook the mod places lands on a game method that is there, and none sits on a method of a game struct.
/// Il2CppInterop hands a hooked struct method a boxed copy of the struct, so the game's call runs on the copy and
/// whatever the method changes is lost. A hook on MoveNext of ConfigManager's Initialize state machine, a struct, did that:
/// the game never saw the load finish and started loading its tables again about once a second. Tagged GameBuild so
/// update-check.py runs it after every game update.
/// </summary>
[Trait("Category", "GameBuild")]
public class HookTargetsGameBuildTests
{
    private enum Miss { None, NoClass, NoMethod, OnStruct }

    [Fact]
    public void Every_hook_is_on_a_game_method_that_runs_on_the_real_object()
    {
        var (hooks, unread) = ModHooks.InMod();
        var misses = hooks.Select(hook => (hook, miss: Check(hook))).Where(found => found.miss != Miss.None).Select(found => $"{found.hook.File}: {found.hook.Type}.{found.hook.Method} {found.miss}");

        Assert.Empty(unread);
        Assert.Contains(hooks, hook => hook.Type == "ConfigManager" && hook.Method == "InitTowerWaveRewardTiers");
        Assert.Empty(misses);
    }

    [Fact]
    public void A_hook_on_the_table_load_state_machine_is_caught()
    {
        const string ns = "GameCore.HotUpdate.";
        var stateMachine = GameTypes.All.Keys.First(name => name.StartsWith(ns + "ConfigManager._Initialize_d__"));
        var source = $"using GameCore.HotUpdate;\nnamespace BedsExpanded.Adapters;\nhooks.Patch(typeof(TableWakes), typeof({stateMachine[ns.Length..]}), \"MoveNext\", postfix: nameof(AfterStep));\n";
        var (hooks, unread) = ModHooks.In("TableWakes.cs", source);

        Assert.Empty(unread);
        Assert.Equal(Miss.OnStruct, Check(Assert.Single(hooks)));
    }

    private static Miss Check(ModHook hook)
    {
        var type = hook.FullNames.Select(name => GameTypes.All.GetValueOrDefault(name)).FirstOrDefault(found => found != null);

        if (type == null) return Miss.NoClass;

        var methods = GameTypes.MethodsNamed(type, hook.Method);

        if (methods.Count == 0) return Miss.NoMethod;

        return type.IsStruct && methods.Any(method => !method.IsStatic) ? Miss.OnStruct : Miss.None;
    }
}
