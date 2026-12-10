using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>Running along a vertical wall with reduced gravity. Jump to wall-jump; chains between walls.</summary>
    internal sealed class WallRunState : MovementState
    {
        const sbyte RightSide = 1;
        const sbyte LeftSide = -1;
        const float MinAlongSpeed = 0.01f;

        public override MovementStateId Id => MovementStateId.WallRun;

        public static bool TryStart(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            WallRunSettings wallRun = motor.Settings.WallRun;

            if (s.Grounded || s.AirTime < wallRun.MinAirTime || s.WallRunCooldown > 0f)
                return false;
            if (input.Move.y < wallRun.RequiredForwardInput)
                return false;
            if (s.HorizontalSpeed < wallRun.MinSpeed || s.Velocity.y < wallRun.MinEntryVerticalSpeed)
                return false;

            Vector3 travel = motor.TravelDirection();
            Vector3 right = Vector3.Cross(Vector3.up, travel);
            return TryStartOnSide(motor, input, travel, right, RightSide)
                || TryStartOnSide(motor, input, travel, -right, LeftSide);
        }

        static bool TryStartOnSide(ParkourMotor motor, in MovementInput input, Vector3 travel, Vector3 direction, sbyte side)
        {
            ref MotorState s = ref motor.State;
            WallRunSettings wallRun = motor.Settings.WallRun;

            if (!ProbeRunnableWall(motor, direction, out Vector3 normal))
                return false;
            if (Vector3.Dot(travel, -normal) >= wallRun.MaxIntoWallDot)
                return false;
            if (s.LastWallNormal != Vector3.zero && Vector3.Angle(normal, s.LastWallNormal) < wallRun.SameWallMinAngle)
                return false;

            s.WallNormal = normal;
            s.WallSide = side;
            motor.ChangeState(MovementStateId.WallRun, input);
            return true;
        }

        /// <summary>A runnable wall must touch both the low and the high probe.</summary>
        static bool ProbeRunnableWall(ParkourMotor motor, Vector3 direction, out Vector3 normal)
        {
            normal = Vector3.zero;
            WallRunSettings wallRun = motor.Settings.WallRun;
            if (!ParkourSensors.ProbeWall(motor, direction, wallRun.DetectDistance, wallRun.LowProbeHeight, out RaycastHit low)
                || !ParkourSensors.ProbeWall(motor, direction, wallRun.DetectDistance, wallRun.HighProbeHeight, out _))
                return false;

            normal = ParkourSensors.Flatten(low.normal);
            return normal != Vector3.zero;
        }

        public override void Enter(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            WallRunSettings wallRun = motor.Settings.WallRun;

            Vector3 horizontal = s.HorizontalVelocity;
            Vector3 along = ParkourSensors.Flatten(Vector3.ProjectOnPlane(horizontal, s.WallNormal)) * horizontal.magnitude;
            float vertical = Mathf.Min(Mathf.Max(s.Velocity.y, 0f) + wallRun.EntryUpwardBoost, wallRun.MaxEntryUpwardSpeed);

            s.Velocity = new Vector3(along.x, vertical, along.z);
            s.IsJumpRising = false;
            s.WallCoyoteAvailable = true;
            motor.Raise(MotorEvents.WallRunStarted);
        }

        public override void Exit(ParkourMotor motor)
        {
            ref MotorState s = ref motor.State;
            s.LastWallNormal = s.WallNormal;
            s.TimeSinceWall = 0f;
            s.WallRunCooldown = motor.Settings.WallRun.ReattachCooldown;
            s.WallSide = 0;
        }

        public override bool CheckTransitions(ParkourMotor motor, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            WallRunSettings wallRun = settings.WallRun;

            if (motor.ConsumeJumpBuffer())
            {
                WallJumpSettings wallJump = settings.WallJump;
                motor.WallJump(s.WallNormal, wallJump.OutSpeed, wallJump.UpSpeed, MotorEvents.WallJumped);
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            if (input.Move.y < wallRun.RequiredForwardInput
                || input.WasPressed(InputButtons.Crouch)
                || s.StateTime >= wallRun.MaxDuration)
            {
                s.Velocity += s.WallNormal * wallRun.DetachPushSpeed;
                motor.ChangeState(MovementStateId.Airborne, input);
                return true;
            }

            return false;
        }

        public override void Tick(ParkourMotor motor, in MovementInput input, float dt)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            WallRunSettings wallRun = settings.WallRun;

            if (!ProbeRunnableWall(motor, -s.WallNormal, out Vector3 normal))
            {
                motor.ChangeState(MovementStateId.Airborne, input);
                return;
            }
            s.WallNormal = normal;

            Vector3 along = Vector3.ProjectOnPlane(s.HorizontalVelocity, normal);
            along.y = 0f;
            float speed = along.magnitude;
            if (speed < MinAlongSpeed)
            {
                motor.ChangeState(MovementStateId.Airborne, input);
                return;
            }

            if (speed < wallRun.RunSpeed)
                speed = Mathf.MoveTowards(speed, wallRun.RunSpeed, wallRun.Acceleration * dt);
            motor.SetHorizontalVelocity(along / along.magnitude * speed);
            motor.ApplyGravity(wallRun.GravityOverTime.Evaluate(s.StateTime / wallRun.MaxDuration), dt);

            float verticalBeforeMove = s.Velocity.y;
            motor.MoveAndSlide(dt, -normal * (wallRun.StickSpeed * dt));

            if (verticalBeforeMove <= settings.Collision.MaxLandingRiseSpeed && motor.ProbeGround(snap: false))
                motor.Land(input, -verticalBeforeMove);
        }
    }
}
