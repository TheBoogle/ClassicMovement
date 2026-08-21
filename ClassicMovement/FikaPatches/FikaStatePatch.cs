using EFT;
using Fika.Core.Main.ObservedClasses.MovementStates;
using SPT.Reflection.Patching;
using System;
using System.Reflection;

namespace OldTarkovMovement
{
    public class FikaStateEnterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            // Replace with the target method's type and name
            return typeof(SprintPlayerState).GetMethod(nameof(SprintPlayerState.Enter), BindingFlags.Public | BindingFlags.Instance);
        }

        [PatchPostfix]
        private static void Prefix(SprintPlayerState __instance)
        {
            try
            {
                var MovementContextField = typeof(SprintPlayerState).GetField("MovementContext", BindingFlags.NonPublic | BindingFlags.Instance);
                MovementContext MovementContext = (MovementContext)MovementContextField.GetValue(__instance);

                MovementContext.SetPatrol(true);
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError($"GenericPatch Prefix failed: {ex}");
                return;
            }
        }
    }

    public class FikaStateExitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            // Replace with the target method's type and name
            return typeof(SprintPlayerState).GetMethod(nameof(SprintPlayerState.Exit), BindingFlags.Public | BindingFlags.Instance);
        }

        [PatchPostfix]
        private static void Prefix(SprintPlayerState __instance)
        {
            try
            {
                var MovementContextField = typeof(SprintPlayerState).GetField("MovementContext", BindingFlags.NonPublic | BindingFlags.Instance);
                MovementContext MovementContext = (MovementContext)MovementContextField.GetValue(__instance);

                MovementContext.SetPatrol(false);
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError($"GenericPatch Prefix failed: {ex}");
                return;
            }
        }
    }
}
