using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 prone idle state.
/// </summary>
[GameClass]
public partial class OldProneIdleState : PronePlayerState
{
    private bool _isActive;
    private Vector3 _proposedPosition;

    public partial OldProneIdleState(MovementContext movementContext);

    partial void OnCreated(MovementContext movementContext)
    {
        movementContext.IsInPronePose = false;
    }

    public override void Jump()
    {
        Prone();
    }

    public override void BlindFire(int b)
    {
        base.BlindFire(0);
    }

    public override void ChangePose(float poseDelta)
    {
        Prone();

        if (!MovementContext.IsInPronePose)
        {
            MovementContext.SetPoseLevel(0f, true);
        }
    }

    public override void SetTilt(float tilt)
    {
        if (tilt != 0f && Math.Abs(MovementContext.Tilt - tilt) > 0.001f)
        {
            tilt = MovementContext.CanProneTilt(Math.Sign(tilt)) ? tilt : 0f;
        }

        base.SetTilt(tilt);
    }

    public override void Enter(bool isFromSameState)
    {
        _isActive = true;
        BlindFire(0);
        MovementContext.SetPOMCollider(PlayerOverlapManager.EExtrusionCollider.Prone);
    }

    public override void Exit(bool toSameState)
    {
        _isActive = false;
        MovementContext.SetPOMCollider(PlayerOverlapManager.EExtrusionCollider.Default);
    }

    public override void ManualAnimatorMoveUpdate(float deltaTime)
    {
        ProcessAnimatorMovement(deltaTime);
    }

    public override void SetStep(int step)
    {
        MovementContext.Step = step == 0 || !MovementContext.CanRoll(step) ? 0 : step;
    }

    public override void ProcessAnimatorMovement(float deltaTime)
    {
        var playerAnimatorDeltaPosition = MovementContext.PlayerAnimatorDeltaPosition;
        ApplyGravity(ref playerAnimatorDeltaPosition, deltaTime);

        var canRotate = false;

        if (Math.Abs(MovementContext.Yaw - MovementContext.PreviousYaw) > 1E-45f)
        {
            var animatorDeltaRotation = MovementContext.AnimatorDeltaRotation;
            var rotation = animatorDeltaRotation * animatorDeltaRotation * animatorDeltaRotation;

            canRotate = MovementContext
                .RotationOverlapPrediction(playerAnimatorDeltaPosition, rotation, MovementContext.PlayerTransform.Original)
                .sqrMagnitude < 1E-06f;

            if (canRotate)
            {
                var forward = MovementContext.TransformRotation * rotation * Vector3.forward;
                var side = Vector3.Cross(new Vector3(forward.z, 0f, -forward.x), MovementContext.SurfaceNormal).normalized;

                canRotate &= MovementContext.HasGround(0.55f, side, 0.15f);

                if (canRotate)
                {
                    canRotate &= MovementContext.HasGround(0.75f, -side, 0.15f);
                }
            }
        }

        MovementContext.LimitMotionXZ(ref playerAnimatorDeltaPosition, deltaTime, 0.0009f);

        _proposedPosition = MovementContext.TransformPosition + playerAnimatorDeltaPosition;

        MovementContext.ApplyMotion(playerAnimatorDeltaPosition, deltaTime);
        MovementContext.UpdateDeltaAngle();

        if (!canRotate)
        {
            MovementContext.RotateFail(ECantRotate.NotGround);
        }

        if (canRotate && Mathf.Abs(MovementContext.HandsToBodyAngle) > MovementContext.TrunkRotationLimit)
        {
            ProcessUpperbodyRotation(deltaTime, MovementContext.IsAI);
        }

        if (_isActive)
        {
            MovementContext.SetYawLimit(new Vector2(
                MovementContext.Rotation.x - MovementContext.HandsToBodyAngle - 35f,
                MovementContext.Rotation.x - MovementContext.HandsToBodyAngle + 35f));
        }

        MovementContext.AlignToSurface(deltaTime, null);
    }

    public override void Move(Vector2 direction)
    {
        if (MovementContext.CanMoveInProne)
        {
            base.Move(direction);
        }
    }
}
