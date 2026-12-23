using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Uses the old instant tilt instead of the modern inertia driven one.
/// </summary>
public class OldTiltingFix : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MovementContext),
            "InertiaSmoothTilt",
            [typeof(float), typeof(float)]);
    }

    [PatchPrefix]
    private static bool Prefix(MovementContext __instance, float smoothDiff, float deltaTime)
    {
        try
        {
            __instance.LegacySmoothTilt(smoothDiff, deltaTime);
            return false;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"OldTiltingFix failed: {ex}");
            return true;
        }
    }
}
