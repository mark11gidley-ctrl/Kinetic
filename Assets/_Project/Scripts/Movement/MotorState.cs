using System;
using UnityEngine;

namespace ParkourTag.Movement
{
    public enum MovementStateId : byte
    {
        Grounded,
        Airborne,
        Slide,
        WallRun,
        WallClimb,
        LedgeHang,
        Vault,
        Mantle,
        Roll,
        Stagger,
    }

    /// <summary>
    /// One-shot things that happened during a tick. Presentation (camera, audio, VFX, animation)
    /// reacts to these. They are not raised while re-simulating for reconciliation.
    /// </summary>
    [Flags]
    public enum MotorEvents : uint
    {
        None = 0,
        StateChanged = 1 << 0,
        Jumped = 1 << 1,
        WallJumped = 1 << 2,
        WallKicked = 1 << 3,
        SlideHopped = 1 << 4,
        Landed = 1 << 5,
        Rolled = 1 << 6,
        Staggered = 1 << 7,
        SlideStarted = 1 << 8,
        WallRunStarted = 1 << 9,
        WallClimbStarted = 1 << 10,
        LedgeGrabbed = 1 << 11,
        Vaulted = 1 << 12,
        Mantled = 1 << 13,
        PulledUp = 1 << 14,
        Launched = 1 << 15,
        ChainIncreased = 1 << 16,
    }

    /// <summary>
    /// The complete simulation state of one character. A value type so it can be snapshotted per
    /// tick, compared against the server and restored for re-simulation.
    /// </summary>
    [Serializable]
    public struct MotorState
    {
        public MovementStateId StateId;
        public float StateTime;

        public Vector3 Position;
        public Vector3 Velocity;
        public float Yaw;
        public float CapsuleHeight;
        public bool Crouched;
        public bool Sprinting;

        // Ground
        public bool Grounded;
        public Vector3 GroundNormal;
        public float TimeSinceGrounded;
        public float AirTime;
        public float LastImpactSpeed;

        // Jump
        public float JumpBufferTimer;
        public bool JumpedSinceGrounded;
        public bool IsJumpRising;

        // Walls
        public Vector3 WallNormal;
        public sbyte WallSide;
        public Vector3 LastWallNormal;
        public float TimeSinceWall;
        public bool WallCoyoteAvailable;
        public float WallRunCooldown;
        public bool WallClimbUsed;
        public float ClimbStartSpeed;

        // Ledges and scripted traversal (vault, mantle, pull-up, hang snap)
        public Vector3 LedgePoint;
        public float LedgeCooldown;
        public Vector3 TraverseStart;
        public Vector3 TraverseControl;
        public Vector3 TraverseEnd;
        public float TraverseDuration;
        public Vector3 TraverseExitVelocity;

        // Landing, slide, chaining, volumes
        public float RollInputTimer;
        public float SlideCooldown;
        public int ChainCount;
        public float ChainTimer;
        public float VolumeCooldown;

        public readonly Vector3 HorizontalVelocity => new Vector3(Velocity.x, 0f, Velocity.z);

        public readonly float HorizontalSpeed => new Vector2(Velocity.x, Velocity.z).magnitude;

        public static MotorState Create(Vector3 position, float yaw, float standHeight)
        {
            return new MotorState
            {
                StateId = MovementStateId.Airborne,
                Position = position,
                Yaw = yaw,
                CapsuleHeight = standHeight,
                GroundNormal = Vector3.up,
                TimeSinceGrounded = float.MaxValue,
                TimeSinceWall = float.MaxValue,
            };
        }
    }
}
