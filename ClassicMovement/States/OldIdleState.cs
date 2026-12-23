using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 idle state: no inertia, instant direction changes.
/// </summary>
[GameClass]
public partial class OldIdleState : IdlePlayerState
{
    private bool _sprintQueued;
    private IdlePlayerInertia _oldPlayerInertia;

    public partial OldIdleState(MovementContext movementContext);

    partial void OnCreated(MovementContext movementContext)
    {
        if (!movementContext.IsAI)
        {
            _oldPlayerInertia = new IdlePlayerInertia();
            _oldPlayerInertia.Init(movementContext);
        }
    }

    private static bool HasDirection(Vector2 direction)
    {
        return direction.x > 1E-05f || direction.y > 1E-05f || direction.x < -1E-05f || direction.y < -1E-05f;
    }

    public override void Exit(bool toSameState)
    {
        base.Exit(toSameState);
        MovementContext.HoldBreath(false);
        _sprintQueued = false;
    }

    public override void Enter(bool isFromSameState)
    {
        base.Enter(isFromSameState);
        MovementContext.EnableSprint(false);
        MovementContext.LeftStanceController.SetAnimatorLeftStanceToCacheFromBodyAction(false);
        _oldPlayerInertia?.Enter();
    }

    public override void BlindFire(int b)
    {
        MovementContext.SetBlindFire(b);
    }

    public override void BlendMotion(ref Vector3 motion, float deltaTime)
    {
        motion = Vector3.Lerp(motion, MovementContext.LastBlendMotionDelta * deltaTime, EFTHardSettings.Instance.IdleStateMotionPreservation);
    }

    public override void Vaulting()
    {
        MovementContext.TryVaulting();
    }

    public override void Pickup(bool enabled, Il2CppSystem.Action action)
    {
        MovementContext.OverrideState(MovementContext.PickUpState);
        MovementContext.PickupAction = action;
    }

    public override void Plant(bool enabled, bool multitool, float plantTime, Il2CppSystem.Action<bool> action)
    {
        if (MovementContext.PlantState is MovementState plantState)
        {
            plantState.PlantMultitool = multitool;
            plantState.PlantTime = plantTime;
        }

        MovementContext.OverrideState(MovementContext.PlantState);
        MovementContext.PlantAction = action;
    }

    public override void Examine(bool enabled, Il2CppSystem.Action action)
    {
        MovementContext.OverrideState(MovementContext.PickUpState);
        MovementContext.PickupAction = action;
    }

    public override void Move(Vector2 direction)
    {
        if (HasDirection(direction) && MovementContext.CanWalk)
        {
            direction.x = Math.Sign(direction.x);
            direction.y = Math.Sign(direction.y);
            MovementContext.MovementDirection = direction;
            MovementContext.EnableSprint(_sprintQueued && direction.y > 0.1f);

            if (MovementContext.IsSprintEnabled)
            {
                MovementContext.SetPoseLevel(1f, false);

                if (MovementContext.PoseLevel > 0.9f && MovementContext.SmoothedCharacterMovementSpeed >= 1f)
                {
                    MovementContext.PlayerAnimatorEnableSprint(true, false);
                }
            }

            MovementContext.PlayerAnimatorEnableInert(true);
            return;
        }

        MovementContext.MovementDirection = Vector2.zero;
    }

    public override void ManualAnimatorMoveUpdate(float deltaTime)
    {
        if (!Plugin.ModConfig.RemoveJitteryRotation)
        {
            base.ManualAnimatorMoveUpdate(deltaTime);
            return;
        }

        NoJitteryRotation(deltaTime);
    }

    private void NoJitteryRotation(float deltaTime)
    {
        if (MovementContext.IsInMountedState)
        {
            return;
        }

        UpdateRotationSpeed(deltaTime);

        var targetRotation = Quaternion.AngleAxis(MovementContext.Yaw, Vector3.up) * MovementContext.AnimatorDeltaRotation;
        var eulerRotation = targetRotation.eulerAngles;

        // The modern camera roll is what makes people motion sick.
        eulerRotation.z = 0;

        MovementContext.ApplyRotation(Quaternion.Euler(eulerRotation));
    }

    public override void Jump()
    {
        if (MovementContext.PoseLevel > 0.6f && MovementContext.IsGrounded)
        {
            MovementContext.TryJump();
            return;
        }

        ChangePose(1f - MovementContext.PoseLevel);
    }

    public override void EnableSprint(bool enable, bool isToggle = false)
    {
        if (!isToggle)
        {
            _sprintQueued = enable && MovementContext.CanSprint;
        }
    }

    public override void EnableBreath(bool enable)
    {
        MovementContext.HoldBreath(enable);
    }

    public override void Kick()
    {
        MovementContext.PlayerAnimatorEnableKick(true);
    }

    public override void SetStep(int step)
    {
        if (Mathf.Abs(step) > 0)
        {
            var direction = new Vector3(MovementContext.TransformForwardVector.z, 0f, -MovementContext.TransformForwardVector.x);

            if (MovementContext.OverlapOrHasNoGround(0.3f, direction * Mathf.Sign(step), 0.2f, 3f, 0f))
            {
                MovementContext.Step = 0;
                return;
            }
        }

        MovementContext.Step = step;
    }
}
