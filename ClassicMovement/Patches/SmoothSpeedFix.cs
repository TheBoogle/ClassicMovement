using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;
using UnityEngine;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Keeps the smoothed movement speed in sync with the clamped speed, which stops
/// the speed from lagging behind when the player starts or stops moving.
/// </summary>
public class SmoothSpeedFix : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.ManualUpdate),
            [typeof(float)]);
    }

    [PatchPostfix]
    private static void Postfix(MovementContext __instance, float deltaTime)
    {
        try
        {
            var player = __instance._player;

            if (player is null || player.Physical.Sprinting)
            {
                return;
            }

            var clampedSpeed = __instance.ClampedSpeed;
            var difference = Math.Abs(__instance.SmoothedCharacterMovementSpeed - clampedSpeed);

            if (difference < 1E-45f)
            {
                return;
            }

            if (difference > 0.001f)
            {
                __instance.SmoothedCharacterMovementSpeed = Mathf.Lerp(
                    __instance.SmoothedCharacterMovementSpeed,
                    clampedSpeed,
                    deltaTime * EFTHardSettings.Instance.CHARACTER_SPEED_CHANGING_SPEED);

                return;
            }

            __instance.SmoothedCharacterMovementSpeed = clampedSpeed;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"SmoothSpeedFix failed: {ex}");
        }
    }
}
