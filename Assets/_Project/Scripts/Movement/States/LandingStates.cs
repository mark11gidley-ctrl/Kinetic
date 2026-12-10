using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Timed roll after a hard landing: no stagger, and some of the fall speed becomes forward speed.
    /// </summary>
    internal sealed class RollState : MovementState
    {
        public override MovementStateId Id => MovementStateId.Roll;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            LandingSettings landing = settings.Landing;

            s.Crouched = true;
            s.Sprinting = false;
            motor.TrySetCapsuleHeight(settings.Capsule.CrouchHeight);

            float currentSpeed = s.HorizontalSpeed;
            float speed = Mathf.Max(currentSpeed + s.LastImpactSpeed * landing.RollFallToForward, landing.RollMinSpeed);
            speed = Mathf.Min(speed, Mathf.Max(currentSpeed, settings.Chain.MaxSpeed));
            motor.SetHorizontalVelocity(motor.TravelDirection() * speed);
            motor.AlignVelocityToGround();
            motor.Raise(MotorEvents.Rolled);
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            LandingSettings landing = settings.Landing;

            if (s.StateTime >= landing.RollJumpMinTime && motor.ConsumeJumpBuffer())
            {
                motor.Jump(input);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (s.StateTime < landing.RollDuration)
                return false;

            bool keepSliding = input.IsHeld(InputButtons.Crouch) && s.HorizontalSpeed >= settings.Slide.MinEntrySpeed;
            motor.ChangeState(keepSliding ? MovementStateId.Slide : MovementStateId.Grounded, input);
            return true;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            LandingSettings landing = motor.Settings.Landing;
            motor.TickChainWindow(dt);
            motor.SteerAndDecelerate(input, landing.RollSteerRate, landing.RollDeceleration, dt);
            motor.AlignVelocityToGround();
            motor.MoveAndSlide(dt);

            if (!motor.ProbeGround(snap: true))
                motor.ChangeState(MovementStateId.Airborne, input);
        }
    }

    /// <summary>Hard landing without a roll: speed is lost, control is reduced, chains reset.</summary>
    internal sealed class StaggerState : MovementState
    {
        public override MovementStateId Id => MovementStateId.Stagger;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            motor.SetHorizontalVelocity(s.HorizontalVelocity * motor.Settings.Landing.StaggerSpeedRetention);
            motor.AlignVelocityToGround();
            s.Sprinting = false;
            s.ChainCount = 0;
            s.ChainTimer = 0f;
            motor.Raise(MotorEvents.Staggered);
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            if (motor.State.StateTime < motor.Settings.Landing.StaggerDuration)
                return false;
            motor.ChangeState(MovementStateId.Grounded, input);
            return true;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            MovementSettings settings = motor.Settings;
            GroundSettings ground = settings.Ground;

            motor.GetWish(input, out Vector3 wishDir, out float amount);
            motor.ApplyGroundFriction(ground.Friction, dt);
            motor.Accelerate(wishDir, ground.WalkSpeed * amount * settings.Landing.StaggerControl, ground.Acceleration, dt);
            motor.AlignVelocityToGround();
            motor.MoveAndSlide(dt);

            if (!motor.ProbeGround(snap: true))
                motor.ChangeState(MovementStateId.Airborne, input);
        }
    }
}
