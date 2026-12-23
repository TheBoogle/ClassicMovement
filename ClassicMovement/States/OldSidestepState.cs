using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 sidestep state.
/// </summary>
[GameClass]
public partial class OldSidestepState : SideStepPlayerState
{
    public partial OldSidestepState(MovementContext movementContext);

    public override void Enter(bool isFromSameState)
    {
        base.Enter(isFromSameState);

        if (!isFromSameState)
        {
            var yaw = MovementContext.Yaw - MovementContext.HandsToBodyAngle;
            var trunkRotationLimit = MovementContext.TrunkRotationLimit;

            var yawLimit = new Vector2(yaw - trunkRotationLimit + 1f, yaw + trunkRotationLimit - 1f);

            MovementContext.SetRotationLimit(yawLimit, Player.Constants.STAND_POSE_ROTATION_PITCH_RANGE);
        }

        MovementContext.SetTilt(0f, false);
    }

    public override void Exit(bool toSameState)
    {
        if (!toSameState)
        {
            MovementContext.SetRotationLimit(Player.Constants.FULL_YAW_RANGE, Player.Constants.STAND_POSE_ROTATION_PITCH_RANGE);
            SetStep(0);
        }

        base.Exit(toSameState);
    }

    public override void SetTilt(float tilt)
    {
    }

    public override void Jump()
    {
        SetStep(0);
    }
}
