using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Fika drives its own sprint handling, which leaves the patrol flag off.
/// </summary>
public class FikaStateEnterPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(SprintPlayerState),
            nameof(SprintPlayerState.Enter),
            [typeof(bool)]);
    }

    [PatchPostfix]
    private static void Postfix(SprintPlayerState __instance)
    {
        try
        {
            __instance.MovementContext.SetPatrol(true);
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"FikaStateEnterPatch failed: {ex}");
        }
    }
}

public class FikaStateExitPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(SprintPlayerState),
            nameof(SprintPlayerState.Exit),
            [typeof(bool)]);
    }

    [PatchPostfix]
    private static void Postfix(SprintPlayerState __instance)
    {
        try
        {
            __instance.MovementContext.SetPatrol(false);
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"FikaStateExitPatch failed: {ex}");
        }
    }
}
