using UnityEngine;

namespace ParkourTag.Core
{
    /// <summary>
    /// Fixed-tick configuration shared by offline play, client prediction and the server.
    /// </summary>
    [CreateAssetMenu(menuName = "Parkour Tag/Simulation Settings", fileName = "SimulationSettings")]
    public sealed class SimulationSettings : ScriptableObject
    {
        [Tooltip("Movement simulation ticks per second.")]
        [Min(10)] public int TickRate = 60;

        [Tooltip("Upper bound on catch-up ticks in one rendered frame, so a hitch cannot spiral.")]
        [Min(1)] public int MaxTicksPerFrame = 5;

        public float TickDelta => 1f / TickRate;
    }
}
