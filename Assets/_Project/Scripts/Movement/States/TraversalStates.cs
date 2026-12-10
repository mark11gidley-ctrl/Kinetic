using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// A committed, scripted move along the curve planned by <see cref="ParkourSensors"/>.
    /// The plan was validated for clearance when it was made, so no collision runs here.
    /// </summary>
    internal abstract class TraversalState : MovementState
    {
        protected abstract MotorEvents EnterEvent { get; }

        protected abstract float Ease(float t);

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            s.Grounded = false;
            s.Crouched = true;
            s.Sprinting = false;
            s.IsJumpRising = false;
            s.WallSide = 0;
            motor.TrySetCapsuleHeight(motor.Settings.Capsule.CrouchHeight);
            motor.Raise(EnterEvent);
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            float t = Mathf.Clamp01((s.StateTime + dt) / Mathf.Max(s.TraverseDuration, dt));
            Vector3 next = ParkourSensors.EvaluateCurve(s.TraverseStart, s.TraverseControl, s.TraverseEnd, Ease(t));
            s.Velocity = (next - s.Position) / dt;
            s.Position = next;

            if (t < 1f)
                return;

            s.Velocity = s.TraverseExitVelocity;
            if (motor.ProbeGround(snap: true))
            {
                motor.ResetAirborneFlags();
                motor.AlignVelocityToGround();
                motor.ChangeState(MovementStateId.Grounded, input);
            }
            else
            {
                // Finished over a drop: allow a coyote jump off the far side.
                s.TimeSinceGrounded = 0f;
                s.JumpedSinceGrounded = false;
                motor.ChangeState(MovementStateId.Airborne, input);
            }
        }
    }

    /// <summary>Vault over a low, thin obstacle without losing speed.</summary>
    internal sealed class VaultState : TraversalState
    {
        public override MovementStateId Id => MovementStateId.Vault;
        protected override MotorEvents EnterEvent => MotorEvents.Vaulted;
        protected override float Ease(float t) => t;
    }

    /// <summary>Climb up and onto a ledge (also used for pulling up from a hang).</summary>
    internal sealed class MantleState : TraversalState
    {
        public override MovementStateId Id => MovementStateId.Mantle;
        protected override MotorEvents EnterEvent => MotorEvents.Mantled;
        protected override float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
