using UnityEngine;

namespace ParkourTag.Input
{
    /// <summary>
    /// Look sensitivity and input preferences. The settings menu writes to a runtime copy of this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Parkour Tag/Input Tuning", fileName = "InputTuning")]
    public sealed class InputTuning : ScriptableObject
    {
        [Header("Mouse")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [Min(0f)] public float MouseSensitivity = 0.12f;

        [Header("Gamepad")]
        [Tooltip("Degrees per second at full stick deflection.")]
        [Min(0f)] public float GamepadSensitivity = 240f;

        [Tooltip("Maps stick deflection (0-1) to a rate multiplier (0-1). Bend it for finer aim near centre.")]
        public AnimationCurve GamepadResponse = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(1f, 1f, 2f, 2f));

        [Header("Look")]
        public bool InvertY;
        [Range(-90f, 0f)] public float MinPitch = -89f;
        [Range(0f, 90f)] public float MaxPitch = 89f;

        [Header("Buttons")]
        [Tooltip("Press sprint once to toggle instead of holding.")]
        public bool ToggleSprint;

        [Tooltip("Forward input below this cancels a toggled sprint.")]
        [Range(0f, 1f)] public float ToggleSprintCancelForward = 0.1f;

        [Header("Persistence")]
        public string RebindPrefsKey = "parkourtag.input.rebinds";
    }
}
