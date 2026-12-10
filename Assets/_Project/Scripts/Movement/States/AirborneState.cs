using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>Jumping and falling: gravity, air strafing, coyote jumps and entry into wall and ledge moves.</summary>
    internal sealed class AirborneState : MovementState
    {
        public override MovementStateId Id => MovementStateId.Airborne;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            s.Grounded = false;
            s.WallSide = 0;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;

            if (!s.JumpedSinceGrounded && s.TimeSinceGrounded <= settings.Jump.CoyoteTime && motor.ConsumeJumpBuffer())
            {
                motor.Jump(input);
            }
            else if (s.WallCoyoteAvailable && s.TimeSinceWall <= settings.WallJump.CoyoteTime && motor.ConsumeJumpBuffer())
            {
                WallJumpSettings wallJump = settings.WallJump;
                motor.WallJump(s.LastWallNormal, wallJump.OutSpeed, wallJump.UpSpeed, MotorEvents.WallJumped);
            }

            if (input.Move.y >= settings.Mantle.MinForwardInput
                && ParkourSensors.TryFindClimbableLedge(motor, motor.Forward, out LedgeInfo ledge)
                && LedgeActions.TryMantleOrHang(motor, ledge, requireFalling: true, input))
                return true;

            if (WallClimbState.TryStart(motor, input))
                return true;

            return WallRunState.TryStart(motor, input);
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            AirSettings air = settings.Air;

            s.AirTime += dt;
            if (s.CapsuleHeight < settings.Capsule.StandHeight)
                motor.TrySetCapsuleHeight(settings.Capsule.StandHeight);

            if (s.Velocity.y <= 0f)
                s.IsJumpRising = false;

            float gravityScale = 1f;
            if (s.Velocity.y < 0f)
                gravityScale = air.FallGravityMultiplier;
            else if (s.IsJumpRising && !input.IsHeld(InputButtons.Jump))
                gravityScale = settings.Jump.CutGravityMultiplier;
            motor.ApplyGravity(gravityScale, dt);

            motor.GetWish(input, out Vector3 wishDir, out float amount);
            if (amount > 0f)
            {
                float targetSpeed = input.IsHeld(InputButtons.Sprint) ? settings.Ground.SprintSpeed : settings.Ground.WalkSpeed;
                motor.AirAccelerate(wishDir, targetSpeed * amount, dt);
            }

            float verticalBeforeMove = s.Velocity.y;
            motor.MoveAndSlide(dt);

            if (verticalBeforeMove <= settings.Collision.MaxLandingRiseSpeed && motor.ProbeGround(snap: false))
                motor.Land(input, -verticalBeforeMove);
        }
    }
}
