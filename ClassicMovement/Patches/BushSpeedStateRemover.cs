using EFT.Interactive;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;
using UnityEngine;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Bushes (and anything else with a swamp speed limit) no longer slow the player down.
/// </summary>
public class BushSpeedStateRemover : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // The game inlines MovementContext.OnEnterObstacle into ObstacleCollider.OnTriggerEnter,
        // so the trigger is the method that actually has to be stopped.
        return AccessTools.Method(
            typeof(ObstacleCollider),
            nameof(ObstacleCollider.OnTriggerEnter),
            [typeof(Collider)]);
    }

    [PatchPrefix]
    private static bool Prefix(ObstacleCollider __instance)
    {
        try
        {
            // Bushes use the swamp speed limit. Water does too, but that is a rare edge case.
            return !__instance._hasSwampSpeedLimit;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"BushSpeedStateRemover failed: {ex}");
            return true;
        }
    }
}
