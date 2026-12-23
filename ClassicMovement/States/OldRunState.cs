using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 run state: old direction smoothing and rotation handling.
/// </summary>
[GameClass]
public partial class OldRunState : MovePlayerState
{
    protected Vector2 QueuedDirection;
    protected AnimationCurve DirectionCurve;
    protected bool HasExited;

    private Vector2 _lastQueuedDirection;
    private Vector2 _startDirection;
    private float _lerpTime;
    private float _lerpDuration;
    private int _framesWithoutInput;
    private int _framesWithInput;
    private int _inputFrames;
    private float _yaw;
    private bool _sprintPending;

    public partial OldRunState(MovementContext movementContext);

    partial void OnCreated(MovementContext movementContext)
    {
        DirectionCurve = EFTHardSettings.Instance.DIRECTION_CURVE;
    }

    public override void Enter(bool isFromSameState)
    {
        base.Enter(isFromSameState);

        if (MovementContext.IsHoldingBreath())
        {
            MovementContext.EnableSprint(true);
        }

        QueuedDirection = MovementContext.MovementDirection;
        _framesWithoutInput = 0;
        _framesWithInput = 0;
        _inputFrames = 0;
        _lastQueuedDirection = Vector2.zero;
        _yaw = MovementContext.TransformRotation.eulerAngles.y;
        HasExited = false;
    }

    public override void Exit(bool toSameState)
    {
        base.Exit(toSameState);
        HasExited = true;
    }

    public override void ManualAnimatorMoveUpdate(float deltaTime)
    {
        if (HasExited)
        {
            return;
        }

        ProcessInputDirection(deltaTime);

        if (!HasNoInputForLongTime() && MovementContext.InteractionInfo.WorldInteractiveObject == null && MovementContext.CanWalk)
        {
            QueuedDirection = Vector2.zero;
            UpdateRotationAndPosition(deltaTime);
        }
        else
        {
            MovementContext.MovementDirection = MovementContext.MovementDirection.normalized;
            MovementContext.PlayerAnimatorEnableInert(false);
        }

        if (MovementContext.MovementDirection.y <= 0.1f)
        {
            return;
        }

        if (_sprintPending)
        {
            MovementContext.EnableSprint(true);
            _sprintPending = false;
        }

        if (MovementContext.IsSprintEnabled && MovementContext.PoseLevel > 0.9f && MovementContext.SmoothedCharacterMovementSpeed >= 1f)
        {
            MovementContext.PlayerAnimatorEnableSprint(true, false);
        }
    }

    public override void Vaulting()
    {
        MovementContext.TryVaulting();
    }

    public override bool HasNoInputForLongTime()
    {
        return _framesWithoutInput > 10 || _framesWithoutInput > _framesWithInput;
    }

    public override void UpdateRotationAndPosition(float deltaTime)
    {
        ProcessYawRotation(deltaTime);
        UpdatePosition(deltaTime);
    }

    private void ProcessYawRotation(float deltaTime)
    {
        UpdateRotationSpeed(deltaTime);

        var deltaAngle = Mathf.DeltaAngle(MovementContext.Yaw, _yaw);
        var multiplier = Mathf.InverseLerp(10f, 45f, Mathf.Abs(deltaAngle)) + 1f;

        _yaw = Mathf.LerpAngle(_yaw, MovementContext.Yaw, EFTHardSettings.Instance.TRANSFORM_ROTATION_LERP_SPEED * deltaTime * multiplier);

        MovementContext.ApplyRotation(Quaternion.AngleAxis(_yaw, Vector3.up) * MovementContext.AnimatorDeltaRotation);
    }

    public override void UpdatePosition(float deltaTime)
    {
        var playerAnimatorDeltaPosition = MovementContext.PlayerAnimatorDeltaPosition;

        MovementContext.ProjectMotionToSurface(ref playerAnimatorDeltaPosition);
        ApplyGravity(ref playerAnimatorDeltaPosition, deltaTime);
        LimitMotion(ref playerAnimatorDeltaPosition, deltaTime);
        MovementContext.ApplyMotion(playerAnimatorDeltaPosition, deltaTime);

        if (!MovementContext.IsGrounded)
        {
            MovementContext.PlayerAnimatorEnableFallingDown(true);
        }
    }

    private void ProcessInputDirection(float deltaTime)
    {
        if (Math.Abs(QueuedDirection.y) < 1E-45f && Math.Abs(QueuedDirection.x) < 1E-45f)
        {
            _framesWithoutInput++;
            _inputFrames = 0;
            return;
        }

        _framesWithInput++;
        _inputFrames++;
        _framesWithoutInput = 0;

        if (QueuedDirection != _lastQueuedDirection)
        {
            _lerpTime = 0f;
            _lerpDuration = DirectionCurve.Evaluate(MovementContext.SmoothedCharacterMovementSpeed);
            _startDirection = MovementContext.MovementDirection;
            _lastQueuedDirection = QueuedDirection;
        }

        _lerpTime += deltaTime;

        var t = 1f;

        if (_lerpDuration > 0f)
        {
            t = _lerpTime / _lerpDuration;
        }

        MovementContext.MovementDirection = Vector2.Lerp(_startDirection, QueuedDirection, t);

        SetDiscreteDirection(QueuedDirection, MovementContext.MovementDirection);
    }

    protected void SetDiscreteDirection(Vector2 inputDirection, Vector2 lerpedDirection)
    {
        var discreteDirection = MovementDirectionExtension.ConvertToMovementDirection(inputDirection);
        MovementContext.PlayerAnimatorSetDiscreteDirection(discreteDirection);
    }

    public override void Move(Vector2 direction)
    {
        QueuedDirection = direction;
    }

    public override void EnableSprint(bool enabled, bool isToggle = false)
    {
        if (!MovementContext.CanSprint)
        {
            return;
        }

        if (MovementContext.MovementDirection.y > 0.1f)
        {
            MovementContext.EnableSprint(enabled);

            if (!MovementContext.IsSprintEnabled || !MovementContext.SetPoseLevel(1f, false))
            {
                MovementContext.EnableSprint(false);
                return;
            }
        }
        else if (!isToggle)
        {
            _sprintPending = enabled;
        }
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

    public override void ChangePose(float poseDelta)
    {
        MovementContext.SetPoseLevel(MovementContext.PoseLevel + poseDelta, false);

        if (MovementContext.PoseLevel < 0.9f)
        {
            MovementContext.EnableSprint(false);
        }
    }
}
