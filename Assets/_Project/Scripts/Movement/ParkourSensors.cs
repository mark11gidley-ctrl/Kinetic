using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>A grabbable or climbable edge found in front of the character.</summary>
    public struct LedgeInfo
    {
        /// <summary>Point on the walkable top surface just behind the edge.</summary>
        public Vector3 TopPoint;

        /// <summary>Point on the edge itself, at top height.</summary>
        public Vector3 EdgePoint;

        /// <summary>Horizontal outward normal of the face below the edge.</summary>
        public Vector3 Normal;

        /// <summary>Top height above the probing feet position.</summary>
        public float Height;
    }

    /// <summary>A scripted move along a quadratic curve from the current position.</summary>
    public struct TraversalPlan
    {
        public Vector3 Control;
        public Vector3 End;
        public float Duration;
        public Vector3 ExitVelocity;
    }

    /// <summary>
    /// Environment queries for parkour moves: walls, ledges, vault and mantle planning.
    /// Uses raycasts, sphere casts and capsule casts only; no allocations.
    /// </summary>
    public static class ParkourSensors
    {
        const float Half = 0.5f;
        const float MinFlatSqr = 1e-4f;

        /// <summary>Sphere-casts from inside the capsule toward a wall at a fraction of body height.</summary>
        public static bool ProbeWall(ParkourMotor motor, Vector3 direction, float reach, float heightFraction, out RaycastHit hit)
        {
            ref MotorState s = ref motor.State;
            MotorPhysics physics = motor.Physics;
            float probeRadius = motor.Settings.Collision.ProbeRadius;
            Vector3 origin = s.Position + Vector3.up * (s.CapsuleHeight * heightFraction);
            float distance = physics.Radius - probeRadius + reach;
            return physics.SphereCast(origin, probeRadius, direction, distance, out hit) && physics.IsWallFace(hit.normal);
        }

        /// <summary>
        /// Finds a ledge whose top is between <paramref name="minHeight"/> and <paramref name="maxHeight"/>
        /// above <paramref name="feet"/>, within <paramref name="reach"/> of the capsule surface.
        /// </summary>
        public static bool TryFindLedge(ParkourMotor motor, Vector3 feet, Vector3 direction,
            float minHeight, float maxHeight, float reach, out LedgeInfo ledge)
        {
            ledge = default;
            if (maxHeight <= minHeight)
                return false;

            MotorPhysics physics = motor.Physics;
            CollisionSettings collision = motor.Settings.Collision;
            float probeRadius = collision.ProbeRadius;

            // 1. Thin capsule spanning the height band finds the face.
            Vector3 bottom = feet + Vector3.up * Mathf.Max(minHeight, probeRadius);
            Vector3 top = feet + Vector3.up * Mathf.Max(maxHeight - probeRadius, minHeight);
            float distance = physics.Radius - probeRadius + reach;
            if (!physics.CapsuleCast(bottom, top, probeRadius, direction, distance, out RaycastHit front)
                || !physics.IsWallFace(front.normal))
                return false;

            Vector3 normal = Flatten(front.normal);
            if (normal == Vector3.zero)
                return false;

            // 2. Ray down just inside the face finds the walkable top.
            Vector3 topOrigin = front.point - normal * collision.LedgeTopInset;
            topOrigin.y = feet.y + maxHeight + collision.LedgeProbeHeadroom;
            if (physics.CheckSphere(topOrigin, probeRadius))
                return false;

            float rayLength = maxHeight - minHeight + collision.LedgeProbeHeadroom;
            if (!physics.Raycast(topOrigin, Vector3.down, rayLength, out RaycastHit topHit) || !physics.IsWalkable(topHit.normal))
                return false;

            float height = topHit.point.y - feet.y;
            if (height < minHeight || height > maxHeight)
                return false;

            // 3. Ray just below the top refines the exact edge and face normal.
            Vector3 edgePoint = new Vector3(front.point.x, topHit.point.y, front.point.z);
            Vector3 edgeOrigin = new Vector3(feet.x, topHit.point.y - collision.LedgeEdgeDrop, feet.z);
            float edgeDistance = distance + probeRadius + collision.LedgeTopInset;
            if (physics.Raycast(edgeOrigin, -normal, edgeDistance, out RaycastHit edge) && physics.IsWallFace(edge.normal))
            {
                Vector3 refined = Flatten(edge.normal);
                if (refined != Vector3.zero)
                {
                    normal = refined;
                    edgePoint = new Vector3(edge.point.x, topHit.point.y, edge.point.z);
                }
            }

            ledge = new LedgeInfo { TopPoint = topHit.point, EdgePoint = edgePoint, Normal = normal, Height = height };
            return true;
        }

        /// <summary>Finds anything that can be mantled or grabbed while airborne or climbing.</summary>
        public static bool TryFindClimbableLedge(ParkourMotor motor, Vector3 direction, out LedgeInfo ledge)
        {
            MovementSettings settings = motor.Settings;
            float reach = Mathf.Max(settings.Mantle.DetectDistance, settings.Ledge.DetectDistance);
            return TryFindLedge(motor, motor.State.Position, direction,
                settings.Collision.StepHeight, settings.Ledge.MaxGrabHeight, reach, out ledge);
        }

        /// <summary>Plans a vault over a low, thin obstacle in <paramref name="direction"/>.</summary>
        public static bool TryPlanVault(ParkourMotor motor, Vector3 direction, out TraversalPlan plan)
        {
            plan = default;
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            VaultSettings vault = settings.Vault;
            MotorPhysics physics = motor.Physics;
            float crouchHeight = settings.Capsule.CrouchHeight;
            float speed = s.HorizontalSpeed;

            float reach = vault.DetectDistance + speed * vault.LookAheadTime;
            if (!TryFindLedge(motor, s.Position, direction, vault.MinHeight, vault.MaxHeight, reach, out LedgeInfo ledge))
                return false;

            Vector3 inward = -ledge.Normal;
            if (Vector3.Dot(direction, inward) < Mathf.Cos(vault.MaxApproachAngle * Mathf.Deg2Rad))
                return false;

            if (!TryMeasureDepth(motor, ledge, out float depth))
                return false;

            float topY = ledge.TopPoint.y;
            Vector3 landing = ledge.EdgePoint + inward * (depth + physics.Radius + vault.LandingClearance);
            Vector3 landingOrigin = new Vector3(landing.x, topY + vault.Clearance, landing.z);
            float dropSearch = topY - s.Position.y + vault.MaxLandingDrop + vault.Clearance;
            float endY = s.Position.y;
            if (physics.Raycast(landingOrigin, Vector3.down, dropSearch, out RaycastHit ground) && physics.IsWalkable(ground.normal))
                endY = Mathf.Max(ground.point.y + physics.Skin, s.Position.y);

            Vector3 end = new Vector3(landing.x, endY, landing.z);
            if (!physics.CapsuleFits(end, crouchHeight))
                return false;

            Vector3 apex = ledge.EdgePoint + inward * (depth * Half);
            apex.y = topY + vault.Clearance;
            if (!physics.CapsuleFits(apex, crouchHeight))
                return false;

            Vector3 start = s.Position;
            Vector3 control = 2f * apex - Half * (start + end);
            float pathLength = Vector3.Distance(start, control) + Vector3.Distance(control, end);
            float duration = Mathf.Clamp(pathLength / Mathf.Max(speed, vault.MinSpeed), vault.MinDuration, vault.MaxDuration);

            float exitSpeed = Mathf.Max(speed * vault.SpeedRetention + vault.ExitBoost, vault.MinExitSpeed);
            exitSpeed = Mathf.Min(exitSpeed, Mathf.Max(speed, settings.Chain.MaxSpeed));

            plan = new TraversalPlan { Control = control, End = end, Duration = duration, ExitVelocity = direction * exitSpeed };
            return true;
        }

        /// <summary>Plans climbing up onto a ledge (mantle or pull-up).</summary>
        public static bool TryPlanClimbOnto(ParkourMotor motor, in LedgeInfo ledge, float baseDuration, out TraversalPlan plan)
        {
            plan = default;
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;
            MantleSettings mantle = settings.Mantle;
            MotorPhysics physics = motor.Physics;
            float crouchHeight = settings.Capsule.CrouchHeight;

            Vector3 inward = -ledge.Normal;
            Vector3 end = ledge.EdgePoint + inward * (physics.Radius + mantle.Inset);
            end.y = ledge.TopPoint.y;
            Vector3 surfaceOrigin = new Vector3(end.x, end.y + mantle.Clearance, end.z);
            float surfaceSearch = mantle.Clearance + settings.Collision.StepHeight;
            if (physics.Raycast(surfaceOrigin, Vector3.down, surfaceSearch, out RaycastHit surface) && physics.IsWalkable(surface.normal))
                end.y = surface.point.y;
            end.y += physics.Skin;

            if (!physics.CapsuleFits(end, crouchHeight))
                return false;

            Vector3 start = s.Position;
            float climbHeight = Mathf.Max(0f, end.y - start.y);
            Vector3 control = new Vector3(start.x, end.y + mantle.Clearance + climbHeight * mantle.ArcHeightFactor, start.z);
            Vector3 riseCheck = new Vector3(start.x, end.y + mantle.Clearance, start.z);
            if (!physics.CapsuleFits(riseCheck, crouchHeight))
                return false;

            float exitSpeed = Mathf.Max(s.HorizontalSpeed * mantle.SpeedRetention, mantle.ExitSpeed);
            plan = new TraversalPlan
            {
                Control = control,
                End = end,
                Duration = baseDuration + mantle.DurationPerMeter * climbHeight,
                ExitVelocity = inward * exitSpeed,
            };
            return true;
        }

        /// <summary>Where the feet go while hanging from <paramref name="ledge"/>.</summary>
        public static bool TryGetHangPosition(ParkourMotor motor, in LedgeInfo ledge, out Vector3 hangFeet)
        {
            MovementSettings settings = motor.Settings;
            LedgeSettings ledgeSettings = settings.Ledge;
            MotorPhysics physics = motor.Physics;

            hangFeet = ledge.EdgePoint + ledge.Normal * (physics.Radius + ledgeSettings.WallOffset + physics.Skin);
            hangFeet.y = ledge.TopPoint.y - ledgeSettings.HandHeight;
            return physics.CapsuleFits(hangFeet, settings.Capsule.StandHeight);
        }

        /// <summary>Re-finds the hanging ledge from a candidate shimmy position.</summary>
        public static bool TryFindHangLedge(ParkourMotor motor, Vector3 feet, Vector3 wallNormal, out LedgeInfo ledge)
        {
            LedgeSettings ledgeSettings = motor.Settings.Ledge;
            float min = ledgeSettings.HandHeight - ledgeSettings.ShimmyHeightTolerance;
            float max = ledgeSettings.HandHeight + ledgeSettings.ShimmyHeightTolerance;
            float reach = ledgeSettings.DetectDistance + ledgeSettings.WallOffset;
            return TryFindLedge(motor, feet, -wallNormal, min, max, reach, out ledge);
        }

        /// <summary>Marches across the top of an obstacle to find where it ends.</summary>
        static bool TryMeasureDepth(ParkourMotor motor, in LedgeInfo ledge, out float depth)
        {
            VaultSettings vault = motor.Settings.Vault;
            MotorPhysics physics = motor.Physics;
            Vector3 inward = -ledge.Normal;
            int steps = Mathf.CeilToInt(vault.MaxDepth / vault.DepthStep);

            for (int i = 1; i <= steps; i++)
            {
                depth = Mathf.Min(i * vault.DepthStep, vault.MaxDepth);
                Vector3 origin = ledge.EdgePoint + inward * depth + Vector3.up * vault.DepthTolerance;
                if (!physics.Raycast(origin, Vector3.down, vault.DepthTolerance * 2f, out _))
                    return true;
            }

            depth = 0f;
            return false;
        }

        /// <summary>Horizontal unit vector of <paramref name="v"/>, or zero when it is (nearly) vertical.</summary>
        public static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > MinFlatSqr ? v.normalized : Vector3.zero;
        }

        /// <summary>Evaluates a quadratic Bezier curve.</summary>
        public static Vector3 EvaluateCurve(Vector3 start, Vector3 control, Vector3 end, float t)
        {
            float u = 1f - t;
            return u * u * start + 2f * u * t * control + t * t * end;
        }
    }
}
