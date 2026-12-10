using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Deterministic, fixed-tick kinematic character simulation driven by a finite state machine.
    /// Plain C# so the same code runs offline, as client prediction and on the server.
    /// All persistent data lives in <see cref="MotorState"/>; states are stateless.
    /// </summary>
    public sealed class ParkourMotor
    {
        const int MaxTransitionsPerTick = 4;
        const int VolumeBufferSize = 8;
        const float MinDirectionSqr = 1e-6f;

        readonly MovementSettings settings;
        readonly MotorPhysics physics;
        readonly MovementState[] states;
        readonly Collider[] volumeBuffer = new Collider[VolumeBufferSize];
        readonly float jumpVelocity;
        MotorState state;

        public ParkourMotor(MovementSettings settings, CapsuleCollider shape, Vector3 position, float yaw)
        {
            this.settings = settings;
            physics = new MotorPhysics(settings, shape);
            jumpVelocity = Mathf.Sqrt(2f * settings.Air.Gravity * settings.Jump.Height);
            states = new MovementState[]
            {
                new GroundedState(),
                new AirborneState(),
                new SlideState(),
                new WallRunState(),
                new WallClimbState(),
                new LedgeHangState(),
                new VaultState(),
                new MantleState(),
                new RollState(),
                new StaggerState(),
            };
            for (int i = 0; i < states.Length; i++)
                Debug.Assert((int)states[i].Id == i, "Movement state table order must match MovementStateId.");

            state = MotorState.Create(position, yaw, settings.Capsule.StandHeight);
        }

        public MovementSettings Settings => settings;
        public MotorPhysics Physics => physics;
        public ref MotorState State => ref state;
        public MovementStateId CurrentState => state.StateId;

        /// <summary>Events raised during the most recent <see cref="Simulate"/> call.</summary>
        public MotorEvents Events { get; private set; }

        public Vector3 Forward => Quaternion.Euler(0f, state.Yaw, 0f) * Vector3.forward;

        public float EyeHeight => state.CapsuleHeight - settings.Capsule.EyeOffsetFromTop;

        /// <summary>Advances the simulation by one fixed tick.</summary>
        public void Simulate(in MovementInput input, float dt)
        {
            Events = MotorEvents.None;
            state.Yaw = input.Yaw;
            UpdateTimers(input, dt);

            physics.Depenetrate(ref state.Position, state.CapsuleHeight);
            ProcessVolumes(input);

            for (int i = 0; i < MaxTransitionsPerTick; i++)
            {
                if (!states[(int)state.StateId].CheckTransitions(this, input))
                    break;
            }

            states[(int)state.StateId].Tick(this, input, dt);
            state.StateTime += dt;
        }

        /// <summary>Replaces the whole state, e.g. with a server snapshot before re-simulating.</summary>
        public void SetState(in MotorState snapshot) => state = snapshot;

        public void Teleport(Vector3 position, float yaw)
        {
            state = MotorState.Create(position, yaw, settings.Capsule.StandHeight);
        }

        public void ChangeState(MovementStateId next, in MovementInput input)
        {
            states[(int)state.StateId].Exit(this);
            state.StateId = next;
            state.StateTime = 0f;
            Raise(MotorEvents.StateChanged);
            states[(int)next].Enter(this, input);
        }

        public void Raise(MotorEvents motorEvent) => Events |= motorEvent;

        void UpdateTimers(in MovementInput input, float dt)
        {
            if (input.WasPressed(InputButtons.Jump))
                state.JumpBufferTimer = settings.Jump.BufferTime;
            else
                state.JumpBufferTimer = Mathf.Max(0f, state.JumpBufferTimer - dt);

            if (!state.Grounded)
            {
                state.TimeSinceGrounded = SafeAdd(state.TimeSinceGrounded, dt);
                if (input.WasPressed(InputButtons.Crouch))
                    state.RollInputTimer = settings.Landing.RollWindow;
            }
            state.RollInputTimer = Mathf.Max(0f, state.RollInputTimer - dt);
            state.TimeSinceWall = SafeAdd(state.TimeSinceWall, dt);
            state.SlideCooldown = Mathf.Max(0f, state.SlideCooldown - dt);
            state.WallRunCooldown = Mathf.Max(0f, state.WallRunCooldown - dt);
            state.LedgeCooldown = Mathf.Max(0f, state.LedgeCooldown - dt);
            state.VolumeCooldown = Mathf.Max(0f, state.VolumeCooldown - dt);
        }

        static float SafeAdd(float value, float dt) => value >= float.MaxValue - dt ? float.MaxValue : value + dt;

        void ProcessVolumes(in MovementInput input)
        {
            if (state.VolumeCooldown > 0f)
                return;

            int count = physics.OverlapVolumes(state.Position, state.CapsuleHeight, volumeBuffer);
            for (int i = 0; i < count; i++)
            {
                if (MotorVolumeRegistry.TryGet(volumeBuffer[i], out IMotorVolume volume))
                {
                    volume.OnMotorOverlap(this, input);
                    if (state.VolumeCooldown > 0f)
                        return;
                }
            }
        }

        // ------------------------------------------------------------------
        // Input helpers

        /// <summary>World-space horizontal wish direction (normalised) and stick magnitude (0-1).</summary>
        public void GetWish(in MovementInput input, out Vector3 direction, out float amount)
        {
            Quaternion yawRotation = Quaternion.Euler(0f, input.Yaw, 0f);
            Vector3 local = new Vector3(input.Move.x, 0f, input.Move.y);
            Vector3 world = yawRotation * local;
            amount = Mathf.Clamp01(world.magnitude);
            direction = amount > 0f ? world / world.magnitude : Vector3.zero;
        }

        public bool ConsumeJumpBuffer()
        {
            if (state.JumpBufferTimer <= 0f)
                return false;
            state.JumpBufferTimer = 0f;
            return true;
        }

        /// <summary>Horizontal direction of travel, falling back to the facing direction when nearly still.</summary>
        public Vector3 TravelDirection()
        {
            Vector3 horizontal = state.HorizontalVelocity;
            return horizontal.sqrMagnitude > MinDirectionSqr ? horizontal.normalized : Forward;
        }

        // ------------------------------------------------------------------
        // Kinematics

        public void ApplyGroundFriction(float friction, float dt)
        {
            Vector3 horizontal = state.HorizontalVelocity;
            float speed = horizontal.magnitude;
            if (speed <= 0f)
                return;

            var ground = settings.Ground;
            float curve = ground.FrictionBySpeed.Evaluate(speed / ground.SprintSpeed);
            float drop = Mathf.Max(speed, ground.StopSpeed) * friction * curve * dt;
            float scale = Mathf.Max(0f, speed - drop) / speed;
            state.Velocity.x *= scale;
            state.Velocity.z *= scale;
        }

        /// <summary>Quake-style acceleration toward <paramref name="wishSpeed"/> along <paramref name="wishDir"/>.</summary>
        public void Accelerate(Vector3 wishDir, float wishSpeed, float acceleration, float dt)
        {
            float current = Vector3.Dot(state.HorizontalVelocity, wishDir);
            float add = wishSpeed - current;
            if (add <= 0f)
                return;
            float accelSpeed = Mathf.Min(acceleration * wishSpeed * dt, add);
            state.Velocity.x += wishDir.x * accelSpeed;
            state.Velocity.z += wishDir.z * accelSpeed;
        }

        /// <summary>Air strafing: only the component along the wish direction is capped.</summary>
        public void AirAccelerate(Vector3 wishDir, float wishSpeed, float dt)
        {
            var air = settings.Air;
            float current = Vector3.Dot(state.HorizontalVelocity, wishDir);
            float add = Mathf.Min(wishSpeed, air.WishSpeedCap) - current;
            if (add > 0f)
            {
                float accelSpeed = Mathf.Min(air.Acceleration * wishSpeed * dt, add);
                state.Velocity.x += wishDir.x * accelSpeed;
                state.Velocity.z += wishDir.z * accelSpeed;
            }
            ClampHorizontalSpeed(air.MaxHorizontalSpeed);
        }

        public void ClampHorizontalSpeed(float maxSpeed)
        {
            Vector3 horizontal = state.HorizontalVelocity;
            float speed = horizontal.magnitude;
            if (speed <= maxSpeed)
                return;
            horizontal *= maxSpeed / speed;
            state.Velocity.x = horizontal.x;
            state.Velocity.z = horizontal.z;
        }

        public void SetHorizontalVelocity(Vector3 horizontal)
        {
            state.Velocity.x = horizontal.x;
            state.Velocity.z = horizontal.z;
        }

        /// <summary>Gives horizontal velocity the vertical component that keeps it on the ground plane.</summary>
        public void AlignVelocityToGround()
        {
            Vector3 n = state.GroundNormal;
            state.Velocity.y = n.y > 0f ? -(n.x * state.Velocity.x + n.z * state.Velocity.z) / n.y : 0f;
        }

        public void ApplyGravity(float multiplier, float dt)
        {
            var air = settings.Air;
            state.Velocity.y = Mathf.Max(state.Velocity.y - air.Gravity * multiplier * dt, -air.MaxFallSpeed);
        }

        /// <summary>Tries to change capsule height; growing fails when there is no headroom.</summary>
        public bool TrySetCapsuleHeight(float height)
        {
            if (height <= state.CapsuleHeight || physics.CapsuleFits(state.Position, height))
            {
                state.CapsuleHeight = height;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Collision

        /// <summary>Moves by velocity * dt plus an optional extra displacement, sliding along surfaces.</summary>
        public void MoveAndSlide(float dt, Vector3 extraDisplacement = default)
        {
            var collision = settings.Collision;
            float skin = physics.Skin;
            Vector3 displacement = state.Velocity * dt + extraDisplacement;
            Vector3 position = state.Position;
            bool steppedUp = false;

            for (int i = 0; i < collision.MaxSlideIterations; i++)
            {
                float distance = displacement.magnitude;
                if (distance < collision.MinMoveDistance)
                    break;

                Vector3 direction = displacement / distance;
                if (!physics.CapsuleCast(position, state.CapsuleHeight, direction, distance + skin, out RaycastHit hit))
                {
                    position += displacement;
                    break;
                }

                float travel = Mathf.Max(0f, hit.distance - skin);
                position += direction * travel;
                Vector3 remaining = direction * (distance - travel);

                bool walkable = physics.IsWalkable(hit.normal);
                if (state.Grounded && !walkable && !steppedUp && TryStepUp(ref position, remaining))
                {
                    steppedUp = true;
                    displacement = Vector3.zero;
                    break;
                }

                Vector3 normal = hit.normal;
                if (state.Grounded && !walkable)
                {
                    // Treat steep surfaces as vertical walls so they never launch or pin a grounded character.
                    Vector3 flat = new Vector3(normal.x, 0f, normal.z);
                    if (flat.sqrMagnitude > MinDirectionSqr)
                        normal = flat.normalized;
                }

                displacement = Vector3.ProjectOnPlane(remaining, normal);
                if (Vector3.Dot(state.Velocity, normal) < 0f)
                    state.Velocity = Vector3.ProjectOnPlane(state.Velocity, normal);
            }

            state.Position = position;
        }

        bool TryStepUp(ref Vector3 position, Vector3 remaining)
        {
            var collision = settings.Collision;
            Vector3 horizontal = new Vector3(remaining.x, 0f, remaining.z);
            float horizontalDistance = horizontal.magnitude;
            if (horizontalDistance < collision.MinMoveDistance)
                return false;

            float skin = physics.Skin;
            float stepHeight = collision.StepHeight;
            Vector3 raised = position;
            if (physics.CapsuleCast(raised, state.CapsuleHeight, Vector3.up, stepHeight + skin, out RaycastHit ceiling))
                stepHeight = Mathf.Max(0f, ceiling.distance - skin);
            raised += Vector3.up * stepHeight;

            Vector3 direction = horizontal / horizontalDistance;
            if (physics.CapsuleCast(raised, state.CapsuleHeight, direction, horizontalDistance + skin, out _))
                return false;
            raised += horizontal;

            if (!physics.CapsuleCast(raised, state.CapsuleHeight, Vector3.down, stepHeight + skin, out RaycastHit floor)
                || !physics.IsWalkable(floor.normal))
                return false;

            position = raised + Vector3.down * Mathf.Max(0f, floor.distance - skin);
            return true;
        }

        /// <summary>
        /// Looks for walkable ground under the capsule. When <paramref name="snap"/> is set the
        /// character is pulled down onto it (for slopes and step-downs). Updates Grounded and GroundNormal.
        /// </summary>
        public bool ProbeGround(bool snap)
        {
            var collision = settings.Collision;
            float skin = physics.Skin;
            float distance = (snap ? collision.GroundSnapDistance : collision.GroundProbeDistance) + skin * 2f;

            if (!physics.CapsuleCast(state.Position + Vector3.up * skin, state.CapsuleHeight, Vector3.down, distance, out RaycastHit hit))
                return SetGrounded(false, Vector3.up);

            Vector3 normal = hit.normal;
            if (!physics.IsWalkable(normal))
            {
                // Capsule edge contacts report a blended normal; ask the surface directly below.
                Vector3 origin = hit.point + Vector3.up * skin * 2f;
                if (physics.Raycast(origin, Vector3.down, skin * 4f, out RaycastHit surface))
                    normal = surface.normal;
            }

            if (!physics.IsWalkable(normal))
                return SetGrounded(false, Vector3.up);

            if (snap)
                state.Position += Vector3.down * Mathf.Max(0f, hit.distance - skin * 2f);
            return SetGrounded(true, normal);
        }

        bool SetGrounded(bool grounded, Vector3 normal)
        {
            state.Grounded = grounded;
            state.GroundNormal = normal;
            if (grounded)
                state.TimeSinceGrounded = 0f;
            return grounded;
        }

        // ------------------------------------------------------------------
        // Shared actions

        public void Jump(in MovementInput input)
        {
            Vector3 horizontal = state.HorizontalVelocity;
            if (state.Sprinting)
                horizontal += Forward * settings.Jump.SprintForwardBoost;

            state.Velocity = new Vector3(horizontal.x, Mathf.Max(state.Velocity.y, 0f) + jumpVelocity, horizontal.z);
            state.Grounded = false;
            state.JumpedSinceGrounded = true;
            state.IsJumpRising = true;
            state.JumpBufferTimer = 0f;
            Raise(MotorEvents.Jumped);
        }

        /// <summary>Pushes off a wall. Keeps speed along the wall and lets the look direction steer the push.</summary>
        public void WallJump(Vector3 wallNormal, float outSpeed, float upSpeed, MotorEvents motorEvent)
        {
            var wallJump = settings.WallJump;
            Vector3 away = new Vector3(wallNormal.x, 0f, wallNormal.z).normalized;
            Vector3 along = Vector3.ProjectOnPlane(state.HorizontalVelocity, away) * wallJump.AlongWallSpeedRetention;

            Vector3 look = Forward;
            Vector3 push = Vector3.Dot(look, away) > 0f
                ? Vector3.Slerp(away, look, wallJump.LookInfluence).normalized
                : away;

            Vector3 horizontal = along + push * outSpeed;
            state.Velocity = new Vector3(horizontal.x, upSpeed, horizontal.z);
            state.Grounded = false;
            state.JumpedSinceGrounded = true;
            state.IsJumpRising = true;
            state.JumpBufferTimer = 0f;
            state.WallCoyoteAvailable = false;
            state.LastWallNormal = wallNormal;
            state.TimeSinceWall = 0f;
            Raise(motorEvent);
            ApplyChainBonus(settings.Chain.WallKickBonus);
        }

        /// <summary>
        /// Adds a decaying speed bonus for linking moves together. Never pushes past the chain speed cap.
        /// </summary>
        public void ApplyChainBonus(float baseBonus)
        {
            var chain = settings.Chain;
            state.ChainCount = state.ChainTimer > 0f ? Mathf.Min(state.ChainCount + 1, chain.MaxCount) : 1;
            state.ChainTimer = chain.Window;

            float bonus = baseBonus * Mathf.Pow(chain.Decay, state.ChainCount - 1);
            Vector3 horizontal = state.HorizontalVelocity;
            float speed = horizontal.magnitude;
            if (speed >= chain.MaxSpeed || speed <= 0f)
                return;

            float boosted = Mathf.Min(speed + bonus, chain.MaxSpeed);
            SetHorizontalVelocity(horizontal * (boosted / speed));
            Raise(MotorEvents.ChainIncreased);
        }

        /// <summary>Counts down the chain window. Called only by ground states so air time never breaks a chain.</summary>
        public void TickChainWindow(float dt)
        {
            if (state.ChainTimer <= 0f)
                return;
            state.ChainTimer -= dt;
            if (state.ChainTimer <= 0f)
            {
                state.ChainTimer = 0f;
                state.ChainCount = 0;
            }
        }

        /// <summary>
        /// Turns horizontal velocity toward the stick at a limited rate and bleeds off speed.
        /// Used by momentum states (slide, roll) where the stick steers but cannot accelerate.
        /// </summary>
        public void SteerAndDecelerate(in MovementInput input, float degreesPerSecond, float deceleration, float dt)
        {
            Vector3 horizontal = state.HorizontalVelocity;
            float speed = horizontal.magnitude;
            if (speed <= 0f)
                return;

            GetWish(input, out Vector3 wishDir, out float amount);
            if (amount > 0f)
                horizontal = Vector3.RotateTowards(horizontal, wishDir * speed, degreesPerSecond * Mathf.Deg2Rad * amount * dt, 0f);

            float newSpeed = Mathf.Max(0f, speed - deceleration * dt);
            SetHorizontalVelocity(horizontal.normalized * newSpeed);
        }

        /// <summary>Clears per-airtime flags (coyote, wall-climb use, last wall) on touchdown.</summary>
        public void ResetAirborneFlags()
        {
            state.Grounded = true;
            state.TimeSinceGrounded = 0f;
            state.JumpedSinceGrounded = false;
            state.IsJumpRising = false;
            state.WallClimbUsed = false;
            state.WallCoyoteAvailable = false;
            state.LastWallNormal = Vector3.zero;
            state.AirTime = 0f;
        }

        /// <summary>Resolves a touchdown into roll, stagger, slide or a normal landing.</summary>
        public void Land(in MovementInput input, float impactSpeed)
        {
            ResetAirborneFlags();
            state.LastImpactSpeed = impactSpeed;
            AlignVelocityToGround();
            Raise(MotorEvents.Landed);

            var landing = settings.Landing;
            if (impactSpeed >= landing.HardLandingSpeed)
            {
                ChangeState(state.RollInputTimer > 0f ? MovementStateId.Roll : MovementStateId.Stagger, input);
                return;
            }

            if (input.IsHeld(InputButtons.Crouch) && state.HorizontalSpeed >= settings.Slide.MinEntrySpeed)
            {
                ChangeState(MovementStateId.Slide, input);
                return;
            }

            ChangeState(MovementStateId.Grounded, input);
        }

        /// <summary>Starts a scripted vault, mantle or pull-up along a quadratic curve.</summary>
        public void BeginTraversal(in TraversalPlan plan, MovementStateId traversalState, in MovementInput input)
        {
            state.TraverseStart = state.Position;
            state.TraverseControl = plan.Control;
            state.TraverseEnd = plan.End;
            state.TraverseDuration = plan.Duration;
            state.TraverseExitVelocity = plan.ExitVelocity;
            ChangeState(traversalState, input);
        }

        /// <summary>Launches the character, e.g. from a jump pad.</summary>
        public void Launch(Vector3 velocity, float cooldown, in MovementInput input)
        {
            state.Velocity = velocity;
            state.Grounded = false;
            state.IsJumpRising = false;
            state.JumpedSinceGrounded = true;
            state.VolumeCooldown = cooldown;
            state.TimeSinceGrounded = float.MaxValue;
            Raise(MotorEvents.Launched);
            if (state.StateId != MovementStateId.Airborne)
                ChangeState(MovementStateId.Airborne, input);
        }
    }
}
