using System.Collections.Generic;
using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>A trigger volume that affects characters overlapping it (jump pads, later ziplines).</summary>
    public interface IMotorVolume
    {
        /// <summary>
        /// Called during simulation while the motor overlaps the volume. Must be deterministic,
        /// because it also runs during re-simulation.
        /// </summary>
        void OnMotorOverlap(ParkourMotor motor, in MovementInput input);
    }

    /// <summary>
    /// Maps trigger colliders to their volume so the motor never calls GetComponent at runtime.
    /// </summary>
    public static class MotorVolumeRegistry
    {
        static readonly Dictionary<Collider, IMotorVolume> Volumes = new Dictionary<Collider, IMotorVolume>();

        public static void Register(Collider collider, IMotorVolume volume) => Volumes[collider] = volume;

        public static void Unregister(Collider collider) => Volumes.Remove(collider);

        public static bool TryGet(Collider collider, out IMotorVolume volume) => Volumes.TryGetValue(collider, out volume);
    }
}
