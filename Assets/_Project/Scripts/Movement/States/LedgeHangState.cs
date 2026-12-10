using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Hanging from a ledge. Shimmy with the strafe input, jump to pull up, back + jump to leap
    /// away, crouch to drop.
    /// </summary>
    internal sealed class LedgeHangState : MovementState
    {
        public override MovementStateId Id => MovementStateId.LedgeHang;

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            s.Velocity = Vector3.zero;
            s.Grounded = false;
            s.IsJumpRising = false;
            s.Crouched = false;
            motor.TrySetCapsuleHeight(motor.Settings.Capsule.StandHeight);
            motor.Raise(MotorEvents.LedgeGrabbed);
        }

        public override void Exit(ParkourMotor motor)
        {
            motor.State.LedgeCooldown = motor.Settings.Ledge.RegrabCooldown;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            LedgeSettings ledgeSettings = motor.Settings.Ledge;

            if (s.StateTime < ledgeSettings.SnapDuration)
                return false;

            if (input.WasPressed(InputButtons.Crouch))
            {
                s.Velocity = s.WallNormal * ledgeSettings.DropAwaySpeed;
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (!motor.ConsumeJumpBuffer())
                return false;

            if (input.Move.y <= ledgeSettings.JumpAwayBackInput)
            {
                motor.WallJump(s.WallNormal, ledgeSettings.JumpAwayOutSpeed, ledgeSettings.JumpAwayUpSpeed, MotorEvents.WallJumped);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            var ledge = new LedgeInfo
            {
                TopPoint = s.LedgePoint,
                EdgePoint = s.LedgePoint,
                Normal = s.WallNormal,
                Height = ledgeSettings.HandHeight,
            };
            if (!ParkourSensors.TryPlanClimbOnto(motor, ledge, ledgeSettings.PullUpDuration, out TraversalPlan plan))
                return false;

            motor.BeginTraversal(plan, MovementStateId.Mantle, input);
            motor.Raise(MotorEvents.PulledUp);
            return true;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            LedgeSettings ledgeSettings = motor.Settings.Ledge;
            s.Velocity = Vector3.zero;

            if (s.StateTime < ledgeSettings.SnapDuration)
            {
                float t = Mathf.Clamp01((s.StateTime + dt) / ledgeSettings.SnapDuration);
                s.Position = Vector3.Lerp(s.TraverseStart, s.TraverseEnd, Mathf.SmoothStep(0f, 1f, t));
                return;
            }

            float strafe = input.Move.x;
            if (Mathf.Abs(strafe) < ledgeSettings.ShimmyDeadzone)
                return;

            Vector3 right = Vector3.Cross(Vector3.up, -s.WallNormal);
            Vector3 candidate = s.Position + right * (strafe * ledgeSettings.ShimmySpeed * dt);
            Vector3 lookAhead = candidate + right * (Mathf.Sign(strafe) * motor.Physics.Radius);

            if (!ParkourSensors.TryFindHangLedge(motor, lookAhead, s.WallNormal, out _)
                || !ParkourSensors.TryFindHangLedge(motor, candidate, s.WallNormal, out LedgeInfo ledge)
                || !ParkourSensors.TryGetHangPosition(motor, ledge, out Vector3 hangFeet))
                return;

            s.Velocity = (hangFeet - s.Position) / dt;
            s.Position = hangFeet;
            s.LedgePoint = ledge.EdgePoint;
            s.WallNormal = ledge.Normal;
        }
    }
}
