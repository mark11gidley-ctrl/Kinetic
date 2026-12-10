using System;
using UnityEngine;

namespace ParkourTag.Core
{
    [Flags]
    public enum InputButtons : byte
    {
        None = 0,
        Jump = 1 << 0,
        Sprint = 1 << 1,
        Crouch = 1 << 2,
        Ability = 1 << 3,
    }

    /// <summary>
    /// One simulation tick of player intent. Kept small and blittable so it can be
    /// sent to the server and replayed during reconciliation.
    /// </summary>
    [Serializable]
    public struct MovementInput
    {
        /// <summary>Local-space move stick: x = strafe, y = forward. Magnitude is at most 1.</summary>
        public Vector2 Move;

        /// <summary>Absolute look yaw in degrees.</summary>
        public float Yaw;

        /// <summary>Absolute look pitch in degrees (positive looks down).</summary>
        public float Pitch;

        /// <summary>Buttons held during this tick.</summary>
        public InputButtons Held;

        /// <summary>Buttons that went down since the previous tick.</summary>
        public InputButtons Pressed;

        public readonly bool IsHeld(InputButtons button) => (Held & button) != 0;

        public readonly bool WasPressed(InputButtons button) => (Pressed & button) != 0;
    }

    public interface IMovementInputSource
    {
        /// <summary>Returns the input for the next simulation tick and clears buffered presses.</summary>
        MovementInput ConsumeTickInput();
    }

    public interface ILookSource
    {
        float Yaw { get; }
        float Pitch { get; }
    }
}
