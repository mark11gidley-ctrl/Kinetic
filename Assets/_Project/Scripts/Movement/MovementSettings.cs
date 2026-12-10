using System;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Every movement tunable. Designers edit the asset; code never hard-codes these values.
    /// Distances are metres, speeds metres/second, times seconds, angles degrees.
    /// </summary>
    [CreateAssetMenu(menuName = "Parkour Tag/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        public CapsuleSettings Capsule = new CapsuleSettings();
        public CollisionSettings Collision = new CollisionSettings();
        public GroundSettings Ground = new GroundSettings();
        public AirSettings Air = new AirSettings();
        public JumpSettings Jump = new JumpSettings();
        public SlideSettings Slide = new SlideSettings();
        public WallRunSettings WallRun = new WallRunSettings();
        public WallJumpSettings WallJump = new WallJumpSettings();
        public WallClimbSettings WallClimb = new WallClimbSettings();
        public VaultSettings Vault = new VaultSettings();
        public MantleSettings Mantle = new MantleSettings();
        public LedgeSettings Ledge = new LedgeSettings();
        public LandingSettings Landing = new LandingSettings();
        public ChainSettings Chain = new ChainSettings();
    }

    [Serializable]
    public sealed class CapsuleSettings
    {
        [Min(0.05f)] public float Radius = 0.35f;
        [Min(0.5f)] public float StandHeight = 1.8f;
        [Tooltip("Height while crouching, sliding, rolling, vaulting and mantling.")]
        [Min(0.5f)] public float CrouchHeight = 1.0f;
        [Tooltip("Eye position below the top of the capsule.")]
        [Min(0f)] public float EyeOffsetFromTop = 0.12f;
    }

    [Serializable]
    public sealed class CollisionSettings
    {
        [Tooltip("Layers the character collides with.")]
        public LayerMask EnvironmentMask = ~0;
        [Tooltip("Layers searched for trigger volumes such as jump pads.")]
        public LayerMask VolumeMask = ~0;
        [Tooltip("Removed from both masks at runtime so players never collide with themselves or each other.")]
        public string PlayerLayerName = "Player";

        [Min(0.001f)] public float SkinWidth = 0.02f;
        [Min(1)] public int MaxSlideIterations = 4;
        [Min(1)] public int MaxDepenetrationIterations = 3;
        [Min(0f)] public float MinMoveDistance = 0.0001f;

        [Range(0f, 89f)] public float MaxWalkableSlopeAngle = 50f;
        [Tooltip("Ground search distance while airborne.")]
        [Min(0f)] public float GroundProbeDistance = 0.06f;
        [Tooltip("Ground search distance while grounded; keeps the character glued to slopes and steps down.")]
        [Min(0f)] public float GroundSnapDistance = 0.35f;
        [Tooltip("Vertical speed above which an airborne character cannot land.")]
        public float MaxLandingRiseSpeed = 0.5f;
        [Min(0f)] public float StepHeight = 0.35f;

        [Header("Probes")]
        [Tooltip("Radius of the thin probes used for walls and ledges.")]
        [Min(0.01f)] public float ProbeRadius = 0.15f;
        [Tooltip("A surface whose normal has a larger |y| than this is not a wall face.")]
        [Range(0f, 1f)] public float MaxWallNormalY = 0.3f;
        [Tooltip("How far inside a wall face the downward ledge-top ray starts.")]
        [Min(0f)] public float LedgeTopInset = 0.12f;
        [Tooltip("Extra height above the search band where the ledge-top ray starts.")]
        [Min(0f)] public float LedgeProbeHeadroom = 0.15f;
        [Tooltip("Height below the ledge top used to find the exact edge of the face.")]
        [Min(0f)] public float LedgeEdgeDrop = 0.05f;
    }

    [Serializable]
    public sealed class GroundSettings
    {
        public float WalkSpeed = 5.5f;
        public float SprintSpeed = 9f;
        public float CrouchSpeed = 3f;
        [Tooltip("Forward stick needed before sprint applies.")]
        [Range(0f, 1f)] public float SprintMinForwardInput = 0.5f;

        [Tooltip("Acceleration factor (multiplied by target speed).")]
        public float Acceleration = 12f;
        [Tooltip("Multiplier on acceleration. X = current speed / sprint speed.")]
        public AnimationCurve AccelerationBySpeed = new AnimationCurve(
            new Keyframe(0f, 1.2f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0.7f));

        public float Friction = 7f;
        [Tooltip("Friction treats any speed below this as this speed, so stops are crisp.")]
        public float StopSpeed = 2f;
        [Tooltip("Multiplier on friction. X = current speed / sprint speed. Values below 1 at high speed preserve momentum.")]
        public AnimationCurve FrictionBySpeed = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, 1f), new Keyframe(1.6f, 0.45f));
    }

    [Serializable]
    public sealed class AirSettings
    {
        public float Gravity = 26f;
        [Tooltip("Gravity multiplier while falling, for a snappier arc.")]
        public float FallGravityMultiplier = 1.5f;
        public float MaxFallSpeed = 45f;

        [Tooltip("Air acceleration factor (multiplied by wish speed). Lets players air-strafe.")]
        public float Acceleration = 5f;
        [Tooltip("Cap on speed gained along the wish direction per tick. Small values allow strafe-turning without free speed.")]
        public float WishSpeedCap = 1.1f;
        [Tooltip("Hard cap on horizontal air speed.")]
        public float MaxHorizontalSpeed = 20f;
    }

    [Serializable]
    public sealed class JumpSettings
    {
        public float Height = 1.25f;
        public float CoyoteTime = 0.12f;
        public float BufferTime = 0.12f;
        [Tooltip("Gravity multiplier while rising with jump released. Higher = shorter taps.")]
        public float CutGravityMultiplier = 2.5f;
        [Tooltip("Forward speed added to a jump taken while sprinting.")]
        public float SprintForwardBoost = 0.4f;
    }

    [Serializable]
    public sealed class SlideSettings
    {
        public float MinEntrySpeed = 6.5f;
        public float EntryBoost = 2.5f;
        [Tooltip("Entry boost is skipped while this cooldown runs, so crouch spam cannot gain speed.")]
        public float BoostCooldown = 1f;
        [Tooltip("The entry boost never pushes speed past this.")]
        public float MaxBoostedSpeed = 13f;

        [Tooltip("Flat-ground deceleration in m/s².")]
        public float Deceleration = 3.5f;
        [Tooltip("Multiplier on gravity along the slope. Downhill speeds you up, uphill slows you.")]
        public float SlopeGravityScale = 1f;
        [Tooltip("Degrees per second the slide direction can turn toward the stick.")]
        public float SteerRate = 55f;
        public float ExitSpeed = 3.5f;
        public float MaxSpeed = 22f;
        [Tooltip("Maximum slide time on ground flatter than FlatSlopeAngle.")]
        public float MaxFlatDuration = 1.3f;
        public float FlatSlopeAngle = 5f;
    }

    [Serializable]
    public sealed class WallRunSettings
    {
        public float MinSpeed = 5f;
        [Tooltip("Falling faster than this prevents a wall run from starting.")]
        public float MinEntryVerticalSpeed = -6f;
        public float EntryUpwardBoost = 1.5f;
        public float MaxEntryUpwardSpeed = 3.5f;
        public float MinAirTime = 0.05f;
        [Range(0f, 1f)] public float RequiredForwardInput = 0.1f;

        [Tooltip("Distance beyond the capsule surface to search for a wall.")]
        public float DetectDistance = 0.45f;
        [Tooltip("Dot of velocity against the inward wall normal must be below this (1 = running straight into the wall).")]
        [Range(0f, 1f)] public float MaxIntoWallDot = 0.75f;
        [Tooltip("A new wall must differ from the last one by this many degrees before it can be run again without landing.")]
        public float SameWallMinAngle = 30f;
        [Tooltip("Body height fractions that must both touch the wall.")]
        [Range(0f, 1f)] public float LowProbeHeight = 0.35f;
        [Range(0f, 1f)] public float HighProbeHeight = 0.8f;

        public float RunSpeed = 9.5f;
        public float Acceleration = 8f;
        public float MaxDuration = 1.6f;
        [Tooltip("Gravity multiplier over normalised wall-run time.")]
        public AnimationCurve GravityOverTime = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.5f, 0.15f), new Keyframe(1f, 1f));
        [Tooltip("Speed pushed into the wall each tick to keep contact.")]
        public float StickSpeed = 2f;
        public float DetachPushSpeed = 1.5f;
        public float ReattachCooldown = 0.25f;
    }

    [Serializable]
    public sealed class WallJumpSettings
    {
        public float OutSpeed = 6.5f;
        public float UpSpeed = 7f;
        [Range(0f, 1.5f)] public float AlongWallSpeedRetention = 1f;
        [Tooltip("How much the look direction bends the push-off when looking away from the wall.")]
        [Range(0f, 1f)] public float LookInfluence = 0.35f;
        [Tooltip("Grace period after leaving a wall during which a wall jump is still allowed.")]
        public float CoyoteTime = 0.12f;
    }

    [Serializable]
    public sealed class WallClimbSettings
    {
        public float DetectDistance = 0.5f;
        public float MaxFacingAngle = 35f;
        [Range(0f, 1f)] public float MinForwardInput = 0.5f;
        public float MaxEntryFallSpeed = 4f;
        [Range(0f, 1f)] public float ProbeHeight = 0.6f;

        public float BaseSpeed = 5.5f;
        [Tooltip("Extra climb speed per m/s of horizontal speed at entry.")]
        public float SpeedFromMomentum = 0.25f;
        public float MaxSpeed = 8f;
        [Tooltip("Climb speed multiplier over normalised climb time.")]
        public AnimationCurve SpeedOverTime = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, 0.2f));
        public float MaxDuration = 0.65f;
        public float StickSpeed = 1f;

        [Tooltip("Wall-kick off a climb (turn away and jump).")]
        public float KickOutSpeed = 6.5f;
        public float KickUpSpeed = 6f;
    }

    [Serializable]
    public sealed class VaultSettings
    {
        [Tooltip("Obstacle top height above the feet.")]
        public float MinHeight = 0.45f;
        public float MaxHeight = 1.25f;
        [Tooltip("Obstacles thicker than this become a mantle instead of a vault.")]
        public float MaxDepth = 1.6f;
        public float DepthStep = 0.2f;
        [Tooltip("Top surface may vary by this much before it counts as the far edge.")]
        public float DepthTolerance = 0.15f;

        public float DetectDistance = 0.5f;
        [Tooltip("Extra look-ahead distance per m/s of speed.")]
        public float LookAheadTime = 0.1f;
        public float MinSpeed = 3f;
        [Range(0f, 1f)] public float MinForwardInput = 0.1f;
        public float MaxApproachAngle = 45f;

        [Tooltip("Height of the feet above the obstacle top at the apex.")]
        public float Clearance = 0.3f;
        public float LandingClearance = 0.1f;
        public float MaxLandingDrop = 3f;

        public float MinDuration = 0.25f;
        public float MaxDuration = 0.6f;
        [Range(0f, 1.5f)] public float SpeedRetention = 1f;
        public float ExitBoost = 0.5f;
        public float MinExitSpeed = 5f;
    }

    [Serializable]
    public sealed class MantleSettings
    {
        [Tooltip("Highest ledge (above the feet) that is mantled directly instead of grabbed.")]
        public float MaxHeight = 1.4f;
        public float DetectDistance = 0.45f;
        [Range(0f, 1f)] public float MinForwardInput = 0.3f;
        public float Duration = 0.25f;
        public float DurationPerMeter = 0.12f;
        public float Clearance = 0.1f;
        [Tooltip("Extra arc height per metre climbed, so the feet clear the lip on the way over.")]
        [Min(0f)] public float ArcHeightFactor = 0.5f;
        [Tooltip("How far past the edge the character ends up.")]
        public float Inset = 0.15f;
        [Range(0f, 1f)] public float SpeedRetention = 0.5f;
        public float ExitSpeed = 3f;
    }

    [Serializable]
    public sealed class LedgeSettings
    {
        [Tooltip("Ledge band above the feet that can be grabbed, above Mantle.MaxHeight.")]
        public float MaxGrabHeight = 2.4f;
        public float DetectDistance = 0.45f;
        [Tooltip("Rising faster than this prevents a grab.")]
        public float MaxRiseSpeed = 1.5f;
        [Tooltip("Ledge top height above the feet while hanging.")]
        public float HandHeight = 1.75f;
        public float WallOffset = 0.03f;
        public float SnapDuration = 0.12f;

        public float ShimmySpeed = 1.6f;
        [Range(0f, 1f)] public float ShimmyDeadzone = 0.2f;
        [Tooltip("Allowed change in ledge height between shimmy steps.")]
        public float ShimmyHeightTolerance = 0.25f;
        public float PullUpDuration = 0.5f;
        public float RegrabCooldown = 0.4f;

        [Range(-1f, 0f)] public float JumpAwayBackInput = -0.5f;
        public float JumpAwayOutSpeed = 5f;
        public float JumpAwayUpSpeed = 5.5f;
        public float DropAwaySpeed = 0.5f;
    }

    [Serializable]
    public sealed class LandingSettings
    {
        [Tooltip("Landing faster than this staggers unless a roll was timed.")]
        public float HardLandingSpeed = 15f;
        [Tooltip("Crouch must be pressed within this time before touchdown to roll.")]
        public float RollWindow = 0.25f;
        public float RollDuration = 0.5f;
        public float RollMinSpeed = 5f;
        [Tooltip("Fraction of fall speed converted into forward speed by a roll.")]
        [Range(0f, 1f)] public float RollFallToForward = 0.15f;
        public float RollDeceleration = 2f;
        public float RollSteerRate = 45f;
        public float RollJumpMinTime = 0.2f;

        public float StaggerDuration = 0.45f;
        [Range(0f, 1f)] public float StaggerSpeedRetention = 0.25f;
        [Range(0f, 1f)] public float StaggerControl = 0.3f;
    }

    [Serializable]
    public sealed class ChainSettings
    {
        [Tooltip("Time on the ground before the chain counter resets.")]
        public float Window = 0.6f;
        [Tooltip("Each successive chain link's bonus is multiplied by this.")]
        [Range(0f, 1f)] public float Decay = 0.75f;
        public int MaxCount = 8;
        public float WallKickBonus = 1f;
        public float SlideHopBonus = 0.8f;
        [Tooltip("Chain bonuses never push horizontal speed past this.")]
        public float MaxSpeed = 16f;
    }
}
