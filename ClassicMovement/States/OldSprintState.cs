using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 sprint state.
/// </summary>
[GameClass]
public partial class OldSprintState : OldRunState
{
    private bool _stopSprint;
    private int _lastFrameWithInput;

    public partial OldSprintState(MovementContext movementContext);

    public override void Enter(bool isFromSameState)
    {
        base.Enter(isFromSameState);

        var stateSensitivity = StateSensitivity;
        var rotationSpeedClamp = RotationSpeedClamp;

        MovementContext.UpdateStateValues(ref stateSensitivity, ref rotationSpeedClamp);

        StateSensitivity = stateSensitivity;
        RotationSpeedClamp = rotationSpeedClamp;

        MovementContext.SetPoseLevel(1f, true);
        MovementContext.SetTilt(0f, false);
        MovementContext.SetPatrol(true);
    }

    public override void Exit(bool toSameState)
    {
        base.Exit(toSameState);

        if (!toSameState)
        {
            MovementContext.EnableSprint(false);
            MovementContext.PlayerAnimatorEnableSprint(false, false);
        }

        MovementContext.SetPatrol(false);
        MovementContext.ResetSpeedAfterSprint();
        _stopSprint = false;
    }

    public override void Vaulting()
    {
        MovementContext.TryVaulting();
    }

    public override void ManualAnimatorMoveUpdate(float deltaTime)
    {
        if (HasExited)
        {
            return;
        }

        if ((Math.Abs(QueuedDirection.y) < 1E-45f || _stopSprint || !MovementContext.CanWalk) && Time.frameCount > _lastFrameWithInput)
        {
            MovementContext.PlayerAnimatorEnableSprint(false, false);

            if (Mathf.Abs(QueuedDirection.x) < 1E-45f || _stopSprint)
            {
                MovementContext.PlayerAnimatorEnableInert(false);
            }
        }
        else if (MovementContext.IsSprintEnabled)
        {
            MovementContext.MovementDirection = Vector2.Lerp(MovementContext.MovementDirection, QueuedDirection, deltaTime * EFTHardSettings.Instance.DIRECTION_LERP_SPEED);
            QueuedDirection = Vector2.zero;
            _lastFrameWithInput = Time.frameCount;
            SetDiscreteDirection(QueuedDirection, MovementContext.MovementDirection);
            MovementContext.SprintAcceleration(deltaTime);
            UpdateRotationAndPosition(deltaTime);
        }
        else
        {
            MovementContext.PlayerAnimatorEnableSprint(false, false);
        }

        if (!MovementContext.CanSprint)
        {
            MovementContext.PlayerAnimatorEnableSprint(false, false);
        }
    }

    public override void EnableSprint(bool enabled, bool isToggle = false)
    {
        MovementContext.EnableSprint(enabled && MovementContext.CanSprint);
    }

    public override void SetTilt(float tilt)
    {
    }

    public override void ChangePose(float poseDelta)
    {
        if (poseDelta < 0f)
        {
            _stopSprint = true;
            MovementContext.PlayerAnimatorEnableInert(false);
            MovementContext.SetPoseLevel(0f, true);
        }
    }

    public override void ChangeSpeed(float speedDelta)
    {
    }
}
