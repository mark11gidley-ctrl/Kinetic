using ParkourTag.Core;

namespace ParkourTag.Movement
{
    /// <summary>
    /// One state of the movement FSM. States hold no data of their own; everything persistent
    /// lives in <see cref="MotorState"/> so the motor can be rewound and re-simulated.
    /// Each tick the motor calls <see cref="CheckTransitions"/> (repeatedly, while it keeps
    /// changing state) and then <see cref="Tick"/> once on the resulting state.
    /// </summary>
    public abstract class MovementState
    {
        public abstract MovementStateId Id { get; }

        public virtual void Enter(ParkourMotor motor, in MovementInput input) { }

        public virtual void Exit(ParkourMotor motor) { }

        /// <summary>Pre-move transitions. Returns true when the state changed.</summary>
        public virtual bool CheckTransitions(ParkourMotor motor, in MovementInput input) => false;

        /// <summary>Integrates and moves. May change state after moving (e.g. on landing).</summary>
        public abstract void Tick(ParkourMotor motor, in MovementInput input, float dt);
    }
}
