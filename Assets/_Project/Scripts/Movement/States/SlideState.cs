using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Momentum slide. Keeps speed, gains it downhill, loses it uphill. Jump out to slide-hop,
    /// which feeds the chain bonus.
    /// </summary>
    internal sealed class SlideState : MovementState
    {
        public override MovementStateId Id => MovementStateId.Slide;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            SlideSettings slide = settings.Slide;

            s.Crouched = true;
            s.Sprinting = false;
            motor.TrySetCapsuleHeight(settings.Capsule.CrouchHeight);
            motor.Raise(MotorEvents.SlideStarted);

            if (s.SlideCooldown > 0f)
                return;

            Vector3 horizontal = s.HorizontalVelocity;
            float speed = horizontal.magnitude;
            if (speed > 0f && speed < slide.MaxBoostedSpeed)
            {
                float boosted = Mathf.Min(speed + slide.EntryBoost, slide.MaxBoostedSpeed);
                motor.SetHorizontalVelocity(horizontal * (boosted / speed));
                motor.AlignVelocityToGround();
            }
            s.SlideCooldown = slide.BoostCooldown;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            SlideSettings slide = settings.Slide;

            if (motor.ConsumeJumpBuffer())
            {
                motor.Jump(input);
                motor.ApplyChainBonus(settings.Chain.SlideHopBonus);
                motor.Raise(MotorEvents.SlideHopped);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (!input.IsHeld(InputButtons.Crouch) && motor.TrySetCapsuleHeight(settings.Capsule.StandHeight))
            {
                s.Crouched = false;
                motor.ChangeState(MovementStateId.Grounded, input);
                return true;
            }

            bool tooSlow = s.HorizontalSpeed < slide.ExitSpeed;
            bool flat = Vector3.Angle(s.GroundNormal, Vector3.up) < slide.FlatSlopeAngle;
            if (tooSlow || (flat && s.StateTime >= slide.MaxFlatDuration))
            {
                motor.ChangeState(MovementStateId.Grounded, input);
                return true;
            }

            return false;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            SlideSettings slide = settings.Slide;

            motor.TickChainWindow(dt);
            motor.SteerAndDecelerate(input, slide.SteerRate, slide.Deceleration, dt);

            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, s.GroundNormal)
                               * (settings.Air.Gravity * slide.SlopeGravityScale * dt);
            motor.SetHorizontalVelocity(s.HorizontalVelocity + new Vector3(downhill.x, 0f, downhill.z));
            motor.ClampHorizontalSpeed(slide.MaxSpeed);
            motor.AlignVelocityToGround();
            motor.MoveAndSlide(dt);

            if (!motor.ProbeGround(snap: true))
                motor.ChangeState(MovementStateId.Airborne, input);
        }
    }
}
