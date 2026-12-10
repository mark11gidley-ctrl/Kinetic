using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Running straight up a wall you are facing. Once per airtime. Tops out into a mantle or ledge
    /// hang; jump to wall-kick away.
    /// </summary>
    internal sealed class WallClimbState : MovementState
    {
        public override MovementStateId Id => MovementStateId.WallClimb;

        public static bool TryStart(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            WallClimbSettings climb = motor.Settings.WallClimb;

            if (s.WallClimbUsed || input.Move.y < climb.MinForwardInput || s.Velocity.y < -climb.MaxEntryFallSpeed)
                return false;

            Vector3 forward = motor.Forward;
            if (!ParkourSensors.ProbeWall(motor, forward, climb.DetectDistance, climb.ProbeHeight, out RaycastHit hit))
                return false;

            Vector3 normal = ParkourSensors.Flatten(hit.normal);
            if (normal == Vector3.zero || Vector3.Angle(forward, -normal) > climb.MaxFacingAngle)
                return false;

            s.WallNormal = normal;
            motor.ChangeState(MovementStateId.WallClimb, input);
            return true;
        }

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            WallClimbSettings climb = motor.Settings.WallClimb;

            float momentumSpeed = Mathf.Min(climb.BaseSpeed + s.HorizontalSpeed * climb.SpeedFromMomentum, climb.MaxSpeed);
            s.ClimbStartSpeed = Mathf.Max(momentumSpeed, s.Velocity.y);
            s.Velocity = Vector3.up * s.ClimbStartSpeed;
            s.WallClimbUsed = true;
            s.IsJumpRising = false;
            motor.Raise(MotorEvents.WallClimbStarted);
        }

        public override void Exit(ParkourMotor motor)
        {
            ref MotorState s = ref motor.State;
            s.LastWallNormal = s.WallNormal;
            s.TimeSinceWall = 0f;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            WallClimbSettings climb = motor.Settings.WallClimb;

            // Hanging waits until the climb slows down, so a fast climb carries on into a mantle.
            if (ParkourSensors.TryFindClimbableLedge(motor, -s.WallNormal, out LedgeInfo ledge)
                && LedgeActions.TryMantleOrHang(motor, ledge, true, input))
                return true;

            if (motor.ConsumeJumpBuffer())
            {
                motor.WallJump(s.WallNormal, climb.KickOutSpeed, climb.KickUpSpeed, MotorEvents.WallKicked);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (input.Move.y < climb.MinForwardInput || s.StateTime >= climb.MaxDuration)
            {
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            return false;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            WallClimbSettings climb = motor.Settings.WallClimb;

            if (!ParkourSensors.ProbeWall(motor, -s.WallNormal, climb.DetectDistance, climb.ProbeHeight, out RaycastHit hit))
            {
                motor.ChangeState(MovementStateId.Airborne, input);
                return;
            }

            Vector3 normal = ParkourSensors.Flatten(hit.normal);
            if (normal != Vector3.zero)
                s.WallNormal = normal;

            float vertical = s.ClimbStartSpeed * climb.SpeedOverTime.Evaluate(s.StateTime / climb.MaxDuration);
            s.Velocity = Vector3.up * vertical;
            motor.MoveAndSlide(dt, -s.WallNormal * (climb.StickSpeed * dt));
        }
    }
}
