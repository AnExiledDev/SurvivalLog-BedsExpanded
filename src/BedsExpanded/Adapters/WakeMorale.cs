using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using BedsExpanded.Core;

namespace BedsExpanded.Adapters;

/// <summary>
/// Gives Morale after a full sleep in a bed that has it. The last step of a sleep's effect gives its Vim and Vigor
/// buff (AE_AddAttackerBuff.Run), so the Morale is given right there. The game also runs that step when Stamina fills
/// early, and so does a mod that wakes the player, so the sleep's own timer is checked first (see
/// <see cref="FullSleep"/>). The target was checked in GameAssembly.dll: no relative jump or call in its first 14 bytes.
/// </summary>
internal static class WakeMorale
{
    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;
        hooks.Patch(typeof(WakeMorale), typeof(AE_AddAttackerBuff), "Run", postfix: nameof(AfterBuff), consequence: "a full sleep in the Canopy Bed gives no extra Morale");
    }

    private static void AfterBuff(EffectBtArgs __0)
    {
        try
        {
            if (__0 == null || EffectBtArgsExtension.GetComponent<EffectConfigArgs>(__0) is not { Config: { } effect }) return;
            if (BedRows.OfSleepEffect(effect.ID) is not { GivesMorale: true } kind) return;
            if (!FullSleep.IsFull(__0.MaxLifeDuration, __0.CurLifeDuration)) return;

            var morale = CurrentSettings.Of(kind).WakeMorale;

            if (morale <= 0f) return;

            var sleeper = EffectBtArgsExtension.GetAttackerAndTarget(__0).Item1;

            if (sleeper == null || AgentTools.GetAgentComponent<AttributeComponent>(sleeper) is not { } attributes) return;

            attributes.CostAttrValue(AttrName.Morale, morale, sleeper.InstanceId, __0.ArgsType, false, true);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("giving Morale after a full sleep", ex);
        }
    }
}
