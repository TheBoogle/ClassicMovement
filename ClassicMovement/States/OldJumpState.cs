using EFT;
using SPTushonka.GameClasses;
using System;
using UnityEngine;

namespace OldTarkovMovement.OldMovementStates;

/// <summary>
/// The 12.10 jump state: the old acceleration and air control model.
/// </summary>
[GameClass]
public partial class OldJumpState : JumpPlayerState
{
    private Vector2 _queuedMove;
    private Vector3 _airDirection;
    private float _airSpeed;
    private float _startAirSpeed;
    private Vector3 _liftVelocity;
    private bool _wasSprinting;
    private float _timeInState;
    private float _jumpDelay;
    private JumpPlayerState.EJumpState _stage;
    private float _skillBoost = 1f;
    private int _stillFrames;
    private float _lastY;
    private bool _wasAirborne;
    private float _startY;
    private float _descendTime;
    private Vector3 _velocity;

    public partial OldJumpState(MovementContext movementContext);

    partial void OnCreated(MovementContext movementContext)
    {
        StickToGround = false;
    }

    public override void Enter(bool isFromSameState)
    {
        _queuedMove = Vector2.zero;
        _velocity = Vector3.zero;
        _skillBoost = MovementContext.SkillManager.StrengthBuffJumpHeightInc.Value + 1f;

        MovementContext.HoldBreath(false);
        MovementContext.OnJump();

        _timeInState = 0f;
        _stillFrames = 0;
        _wasSprinting = MovementContext.PreviousState is OldSprintState;
        _stage = JumpPlayerState.EJumpState.PushingFromTheGround;

        var inputMotion = MovementContext.InputMotionBeforeLimit;

        var fallbackDirection = MovementContext.PreviousState is OldRunState
            ? MovementContext.AbsoluteMovementDirection.normalized / 3f
            : Vector3.zero;

        inputMotion = new Vector3(
            Mathf.Abs(inputMotion.x) > Mathf.Abs(fallbackDirection.x) ? inputMotion.x : fallbackDirection.x,
            0f,
            Mathf.Abs(inputMotion.z) > Mathf.Abs(fallbackDirection.z) ? inputMotion.z : fallbackDirection.z);

        _startAirSpeed = inputMotion.magnitude;
        _airSpeed = _startAirSpeed;
        _airDirection = _startAirSpeed > 0.1f ? inputMotion.normalized : MovementContext.TransformForwardVector;
        _startY = MovementContext.TransformPosition.y;
        _descendTime = 0f;

        var speedScale = MovementContext.PhysicalConditionContainsAny(EPhysicalCondition.LeftLegDamaged | EPhysicalCondition.RightLegDamaged)
                         && !MovementContext.PhysicalConditionIs(EPhysicalCondition.OnPainkillers)
            ? 0.66f
            : Mathf.Lerp(1f, 0.66f, MovementContext.Overweight);

        _liftVelocity = EFTHardSettings.Instance.LIFT_VELOCITY_BY_SPEED.Evaluate(_startAirSpeed) * speedScale * Vector3.up;
        _jumpDelay = EFTHardSettings.Instance.JUMP_DELAY_BY_SPEED.Evaluate(_startAirSpeed);

        MovementContext.PlayerAnimatorEnableLanding(false);

        base.Enter(isFromSameState);

        MovementContext.SetTilt(0f, false);
    }

    public override void Exit(bool toSameState)
    {
        base.Exit(toSameState);

        if (MovementContext.IsInPronePose)
        {
            MovementContext.IsInPronePose = MovementContext.CanProne;
        }

        MovementContext.SetTilt(0f, false);
        MovementContext.OnJumpEnd();
    }

    public override void ManualAnimatorMoveUpdate(float deltaTime)
    {
        MovementContext.PlayerAnimatorEnableInert(_queuedMove.magnitude > 0.1f);

        if (_stage == JumpPlayerState.EJumpState.PushingFromTheGround)
        {
            if (!MovementContext.HeadBump(_velocity.y * deltaTime) && _timeInState <= 2f + _jumpDelay)
            {
                if (!MovementContext.IsGrounded && _timeInState > _jumpDelay)
                {
                    _stage = JumpPlayerState.EJumpState.Jump;
                }
            }
            else
            {
                SetBumped();
            }
        }
        else if (_stage == JumpPlayerState.EJumpState.Jump)
        {
            if (_descendTime > EFTHardSettings.Instance.JumpTimeDescendingForStateExit && MovementContext.IsGrounded)
            {
                MovementContext.PlayerAnimatorEnableJump(false);
                MovementContext.PlayerAnimatorEnableLanding(true);

                if (_queuedMove.sqrMagnitude > 0.1f && MovementContext.CanWalk)
                {
                    MovementContext.EnableSprint(_wasSprinting && _queuedMove.y > 0.1f);
                    MovementContext.PlayerAnimatorEnableSprint(MovementContext.IsSprintEnabled, false);
                    MovementContext.MovementDirection = _queuedMove;
                    MovementContext.PlayerAnimatorEnableInert(true);
                }
                else
                {
                    MovementContext.PlayerAnimatorEnableInert(false);
                }
            }

            if (MovementContext.HeadBump(_velocity.y * deltaTime))
            {
                SetBumped();
            }

            if (_wasAirborne)
            {
                if (Mathf.Abs(MovementContext.TransformPosition.y - _lastY) < 0.0001f)
                {
                    _stillFrames++;
                    FreefallTime = deltaTime;

                    if (_stillFrames > 3)
                    {
                        SetBumped();
                    }
                }
                else
                {
                    _stillFrames = 0;
                }
            }
        }

        if (!MovementContext.IsGrounded)
        {
            FreefallTime += deltaTime;
            _lastY = MovementContext.TransformPosition.y;
            _wasAirborne = true;
        }
        else
        {
            FreefallTime = deltaTime;
            _wasAirborne = false;
        }

        _timeInState += deltaTime;

        ApplyMovementAndRotation(deltaTime);
    }

    private void SetBumped()
    {
        MovementContext.PlayerAnimatorEnableJump(false);
        MovementContext.PlayerAnimatorEnableLanding(true);
        _stage = JumpPlayerState.EJumpState.Bumbped;
    }

    public override void ApplyMovementAndRotation(float deltaTime)
    {
        var rotation = Quaternion.Lerp(
            MovementContext.TransformRotation,
            Quaternion.AngleAxis(MovementContext.Yaw, Vector3.up),
            EFTHardSettings.Instance.TRANSFORM_ROTATION_LERP_SPEED * deltaTime);

        MovementContext.ApplyRotation(rotation);

        ApplyAirMotion(deltaTime);

        MovementContext.PlayerAnimatorSetAimAngle(MovementContext.Pitch);
    }

    public override void EnableSprint(bool enable, bool isToggle = false)
    {
        _wasSprinting &= enable && MovementContext.CanSprint;
    }

    private void ApplyAirMotion(float deltaTime)
    {
        var fallingTime = _timeInState - _jumpDelay;

        _velocity = _timeInState < _jumpDelay
            ? Vector3.zero
            : _liftVelocity * _skillBoost + Physics.gravity * fallingTime;

        var targetDirection = MovementContext.TransformVector(new Vector3(_queuedMove.x, 0f, _queuedMove.y).normalized);
        var dot = (int)Vector3.Dot(_airDirection, targetDirection);

        if (MovementContext.TransformPosition.y < _startY)
        {
            _velocity.y += (_startY - MovementContext.TransformPosition.y) / deltaTime * 0.9f;
        }

        var targetSpeed = _startAirSpeed;

        switch (dot)
        {
            case -1:
                targetSpeed = _startAirSpeed * 0.33f;
                break;
            case 0:
                targetSpeed = _startAirSpeed * 0.8f;
                break;
            case 1:
                targetSpeed = Mathf.Max(EFTHardSettings.Instance.AIR_MIN_SPEED, _startAirSpeed * 1.3f);
                break;
        }

        _airSpeed = Mathf.Lerp(_airSpeed, targetSpeed, deltaTime * EFTHardSettings.Instance.AIR_LERP);

        var motion = (_airDirection * _airSpeed + _velocity) * deltaTime;

        if (_stage == JumpPlayerState.EJumpState.Bumbped)
        {
            motion.y = Mathf.Min(motion.y, 0f);
        }

        var y = MovementContext.TransformPosition.y;
        _startY = MovementContext.TransformPosition.y + _velocity.y * deltaTime;

        LimitMotion(ref motion, deltaTime);
        MovementContext.ApplyMotion(motion, deltaTime);

        if (MovementContext.TransformPosition.y - y < 0.001f || _velocity.y < 0f)
        {
            _descendTime += deltaTime;
        }
    }

    public override void Move(Vector2 direction)
    {
        _queuedMove = direction;
    }

    public override void SetTilt(float tilt)
    {
    }
}
