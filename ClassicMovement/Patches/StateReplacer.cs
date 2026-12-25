using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement.Patches;

/// <summary>
/// Replaces the modern movement states with the 12.10 ones.
/// </summary>
public class StateReplacer : ModulePatch
{
    public static bool IsForModern => !Plugin.ModConfig.NostalgiaMode;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MovementContext),
            nameof(MovementContext.GetNewState),
            [typeof(EPlayerState), typeof(bool)]);
    }

    [PatchPrefix]
    private static bool Prefix(MovementContext __instance, ref BaseMovementState __result, EPlayerState name, bool isAI = false)
    {
        if (isAI && !Plugin.ModConfig.BotsUseOldMovement)
        {
            return true;
        }

        try
        {
            switch (name)
            {
                case EPlayerState.Idle:
                    __result = new OldMovementStates.OldIdleState(__instance);
                    return false;

                case EPlayerState.ProneIdle:
                    if (isAI)
                    {
                        return true;
                    }

                    __result = new OldMovementStates.OldProneIdleState(__instance);
                    return false;

                case EPlayerState.Run:
                    __result = new OldMovementStates.OldRunState(__instance);
                    return false;

                case EPlayerState.Sprint:
                    if (IsForModern)
                    {
                        return true;
                    }

                    __result = new OldMovementStates.OldSprintState(__instance);
                    return false;

                case EPlayerState.Jump:
                    if (IsForModern)
                    {
                        return true;
                    }

                    __result = new OldMovementStates.OldJumpState(__instance);
                    return false;

                case EPlayerState.Sidestep:
                    __result = new OldMovementStates.OldSidestepState(__instance);
                    return false;

                default:
                    return true;
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"Could not replace the {name} movement state: {ex}");
            return true;
        }
    }
}
