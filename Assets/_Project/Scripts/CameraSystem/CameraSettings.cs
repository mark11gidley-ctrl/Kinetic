using UnityEngine;

namespace ParkourTag.CameraSystem
{
    /// <summary>First-person camera tunables. Milestone 2 adds FOV kick, tilt, bob, dip and shake here.</summary>
    [CreateAssetMenu(menuName = "Parkour Tag/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Tooltip("Vertical field of view in degrees at rest.")]
        [Range(50f, 120f)] public float BaseFieldOfView = 85f;

        [Tooltip("Smoothing time for eye height changes (crouch, slide, mantle).")]
        [Min(0f)] public float EyeHeightSmoothTime = 0.08f;
    }
}
