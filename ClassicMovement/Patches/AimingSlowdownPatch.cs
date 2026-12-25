using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Lets the player aim without the modern movement speed penalty.
/// </summary>
public class AimingSlowdownPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.SetAimingSlowdown),
            [typeof(bool), typeof(float)]);
    }

    [PatchPrefix]
    private static bool Prefix()
    {
        try
        {
            return Plugin.ModConfig.DoesAimingSlowYouDown;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"AimingSlowdownPatch failed: {ex}");
            return true;
        }
    }
}
