using EFT;
using EFT.Animations;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Removes the small camera roll that makes some players motion sick.
/// </summary>
public class RemoveJitteryRotationPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.PlayerAnimatorSetDeltaRotation),
            [typeof(float)]);
    }

    [PatchPrefix]
    private static bool Prefix(MovementContext __instance)
    {
        try
        {
            return __instance.IsAI;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"RemoveJitteryRotationPatch failed: {ex}");
            return true;
        }
    }
}

/// <summary>
/// Disables the extra camera rotation intensity BSG added to procedural weapon animation.
/// </summary>
public class RemoveStupidMotionSicknessBSGMade : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(ProceduralWeaponAnimation),
            nameof(ProceduralWeaponAnimation.InitTransforms),
            [typeof(TransformLinks), typeof(ContainerCollectionView)]);
    }

    [PatchPostfix]
    private static void Postfix(ProceduralWeaponAnimation __instance)
    {
        try
        {
            __instance.HandsContainer.CameraRotation.InputIntensity = 0f;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"RemoveStupidMotionSicknessBSGMade failed: {ex}");
        }
    }
}
