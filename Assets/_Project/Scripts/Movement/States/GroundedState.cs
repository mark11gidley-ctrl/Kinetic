using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>Walking, sprinting and crouch-walking on walkable ground.</summary>
    internal sealed class GroundedState : MovementState
    {
        public override MovementStateId Id => MovementStateId.Grounded;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            s.Grounded = true;
            s.WallSide = 0;
        }

        public override void Exit(ParkourMotor motor)
        {
            motor.State.Sprinting = false;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;

            if (motor.ConsumeJumpBuffer())
            {
                motor.Jump(input);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (input.IsHeld(InputButtons.Crouch) && !s.Crouched && s.HorizontalSpeed >= settings.Slide.MinEntrySpeed)
            {
                motor.ChangeState(MovementStateId.Slide, input);
                return true;
            }

            if (input.Move.y < settings.Vault.MinForwardInput)
                return false;

            Vector3 direction = motor.TravelDirection();
            if (s.HorizontalSpeed >= settings.Vault.MinSpeed && ParkourSensors.TryPlanVault(motor, direction, out TraversalPlan vault))
            {
                motor.BeginTraversal(vault, MovementStateId.Vault, input);
                return true;
            }

            // Low but deep obstacles (crates, ledges) are stepped onto with a quick mantle.
            if (input.Move.y >= settings.Mantle.MinForwardInput
                && ParkourSensors.TryFindLedge(motor, s.Position, direction, settings.Vault.MinHeight,
                    settings.Vault.MaxHeight, settings.Mantle.DetectDistance, out LedgeInfo ledge)
                && ParkourSensors.TryPlanClimbOnto(motor, ledge, settings.Mantle.Duration, out TraversalPlan mantle))
            {
                motor.BeginTraversal(mantle, MovementStateId.Mantle, input);
                return true;
            }

            return false;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            GroundSettings ground = settings.Ground;
            CapsuleSettings capsule = settings.Capsule;

            motor.TickChainWindow(dt);

            if (input.IsHeld(InputButtons.Crouch))
            {
                s.Crouched = true;
                motor.TrySetCapsuleHeight(capsule.CrouchHeight);
            }
            else if (s.Crouched && motor.TrySetCapsuleHeight(capsule.StandHeight))
            {
                s.Crouched = false;
            }

            s.Sprinting = !s.Crouched && input.IsHeld(InputButtons.Sprint) && input.Move.y >= ground.SprintMinForwardInput;
            float targetSpeed = s.Crouched ? ground.CrouchSpeed : s.Sprinting ? ground.SprintSpeed : ground.WalkSpeed;

            motor.GetWish(input, out Vector3 wishDir, out float amount);
            motor.ApplyGroundFriction(ground.Friction, dt);
            float acceleration = ground.Acceleration * ground.AccelerationBySpeed.Evaluate(s.HorizontalSpeed / ground.SprintSpeed);
            motor.Accelerate(wishDir, targetSpeed * amount, acceleration, dt);
            motor.AlignVelocityToGround();
            motor.MoveAndSlide(dt);

            if (!motor.ProbeGround(snap: true))
                motor.ChangeState(MovementStateId.Airborne, input);
        }
    }
}
