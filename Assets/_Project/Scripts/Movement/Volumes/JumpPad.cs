using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>Launches characters along its local up axis.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class JumpPad : MonoBehaviour, IMotorVolume
    {
        const float GizmoSecondsShown = 0.25f;

        [Tooltip("Launch speed along the pad's up axis.")]
        [SerializeField, Min(0f)] float launchSpeed = 16f;

        [Tooltip("Fraction of the character's horizontal speed kept on launch.")]
        [SerializeField, Range(0f, 1f)] float keepHorizontalSpeed = 0.5f;

        [Tooltip("Seconds before the same character can be launched again by any volume.")]
        [SerializeField, Min(0f)] float cooldown = 0.3f;

        Collider triggerCollider;

        void Awake()
        {
            triggerCollider = GetComponent<Collider>();
            triggerCollider.isTrigger = true;
        }

        void OnEnable() => MotorVolumeRegistry.Register(triggerCollider, this);

        void OnDisable() => MotorVolumeRegistry.Unregister(triggerCollider);

        public void OnMotorOverlap(ParkourMotor motor, in MovementInput input)
        {
            Vector3 velocity = transform.up * launchSpeed + motor.State.HorizontalVelocity * keepHorizontalSpeed;
            motor.Launch(velocity, cooldown, input);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, transform.up * launchSpeed * GizmoSecondsShown);
        }
    }
}
