using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Allocation-free physics queries for one character capsule. The capsule is described by the
    /// position of its feet and its height; it is always upright.
    /// </summary>
    public sealed class MotorPhysics
    {
        const int OverlapBufferSize = 16;
        const int NoLayer = -1;

        readonly CollisionSettings collision;
        readonly CapsuleCollider shape;
        readonly Collider[] overlapBuffer = new Collider[OverlapBufferSize];
        readonly int environmentMask;
        readonly int volumeMask;
        readonly float minWalkableNormalY;
        float shapeHeight = -1f;

        public float Radius { get; }
        public float Skin => collision.SkinWidth;
        public int EnvironmentMask => environmentMask;

        /// <param name="shape">
        /// The character's own capsule. Used for depenetration and ignored by every query.
        /// </param>
        public MotorPhysics(MovementSettings settings, CapsuleCollider shape)
        {
            collision = settings.Collision;
            this.shape = shape;
            Radius = settings.Capsule.Radius;

            int excluded = Physics.IgnoreRaycastLayer;
            int playerLayer = LayerMask.NameToLayer(collision.PlayerLayerName);
            if (playerLayer != NoLayer)
                excluded |= 1 << playerLayer;

            environmentMask = collision.EnvironmentMask & ~excluded;
            volumeMask = collision.VolumeMask & ~excluded;
            minWalkableNormalY = Mathf.Cos(collision.MaxWalkableSlopeAngle * Mathf.Deg2Rad);
        }

        public bool IsWalkable(Vector3 normal) => normal.y >= minWalkableNormalY;

        public bool IsWallFace(Vector3 normal) => Mathf.Abs(normal.y) <= collision.MaxWallNormalY;

        public void GetCapsulePoints(Vector3 feet, float height, out Vector3 bottom, out Vector3 top)
        {
            bottom = feet + Vector3.up * Radius;
            top = feet + Vector3.up * Mathf.Max(Radius, height - Radius);
        }

        public bool CapsuleCast(Vector3 feet, float height, Vector3 direction, float distance, out RaycastHit hit)
        {
            GetCapsulePoints(feet, height, out Vector3 bottom, out Vector3 top);
            return Physics.CapsuleCast(bottom, top, Radius, direction, out hit, distance,
                environmentMask, QueryTriggerInteraction.Ignore);
        }

        public bool CapsuleCast(Vector3 bottom, Vector3 top, float radius, Vector3 direction, float distance, out RaycastHit hit)
        {
            return Physics.CapsuleCast(bottom, top, radius, direction, out hit, distance,
                environmentMask, QueryTriggerInteraction.Ignore);
        }

        public bool SphereCast(Vector3 origin, float radius, Vector3 direction, float distance, out RaycastHit hit)
        {
            return Physics.SphereCast(origin, radius, direction, out hit, distance,
                environmentMask, QueryTriggerInteraction.Ignore);
        }

        public bool Raycast(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
        {
            return Physics.Raycast(origin, direction, out hit, distance,
                environmentMask, QueryTriggerInteraction.Ignore);
        }

        public bool CheckSphere(Vector3 position, float radius)
        {
            return Physics.CheckSphere(position, radius, environmentMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when a capsule of <paramref name="height"/> standing at <paramref name="feet"/> overlaps nothing.</summary>
        public bool CapsuleFits(Vector3 feet, float height)
        {
            GetCapsulePoints(feet + Vector3.up * Skin, height - Skin, out Vector3 bottom, out Vector3 top);
            return !Physics.CheckCapsule(bottom, top, Radius - Skin, environmentMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Pushes the capsule out of any geometry it overlaps. Returns true if it moved.</summary>
        public bool Depenetrate(ref Vector3 feet, float height)
        {
            SyncShape(height);
            bool moved = false;
            for (int iteration = 0; iteration < collision.MaxDepenetrationIterations; iteration++)
            {
                GetCapsulePoints(feet, height, out Vector3 bottom, out Vector3 top);
                int count = Physics.OverlapCapsuleNonAlloc(bottom, top, Radius, overlapBuffer,
                    environmentMask, QueryTriggerInteraction.Ignore);

                bool resolvedAny = false;
                for (int i = 0; i < count; i++)
                {
                    Collider other = overlapBuffer[i];
                    if (other == shape)
                        continue;

                    if (Physics.ComputePenetration(shape, feet, Quaternion.identity,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 direction, out float distance))
                    {
                        feet += direction * (distance + Skin);
                        resolvedAny = true;
                    }
                }

                if (!resolvedAny)
                    break;
                moved = true;
            }
            return moved;
        }

        /// <summary>Fills <paramref name="results"/> with trigger volumes the capsule overlaps.</summary>
        public int OverlapVolumes(Vector3 feet, float height, Collider[] results)
        {
            GetCapsulePoints(feet, height, out Vector3 bottom, out Vector3 top);
            return Physics.OverlapCapsuleNonAlloc(bottom, top, Radius, results, volumeMask, QueryTriggerInteraction.Collide);
        }

        void SyncShape(float height)
        {
            if (Mathf.Approximately(shapeHeight, height))
                return;
            shapeHeight = height;
            shape.direction = 1;
            shape.radius = Radius;
            shape.height = height;
            shape.center = new Vector3(0f, height * 0.5f, 0f);
        }
    }
}
