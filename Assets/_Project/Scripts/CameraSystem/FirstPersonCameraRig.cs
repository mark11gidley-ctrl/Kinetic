using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;

namespace ParkourTag.CameraSystem
{
    /// <summary>
    /// Eye pivot that the Cinemachine camera hard-locks to. Positions itself at the character's
    /// interpolated eye height and rotates with the latest per-frame look input, so aiming never
    /// waits for a simulation tick.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class FirstPersonCameraRig : MonoBehaviour
    {
        [SerializeField] ParkourCharacter character;
        [Tooltip("Component implementing ILookSource, e.g. ParkourInputReader.")]
        [SerializeField] MonoBehaviour lookSource;
        [SerializeField] CameraSettings settings;

        ILookSource look;
        float eyeHeight;
        float eyeHeightVelocity;

        void Awake()
        {
            look = lookSource as ILookSource;
        }

        void Start()
        {
            eyeHeight = character.Motor.EyeHeight;
        }

        void LateUpdate()
        {
            if (!character.IsInitialized)
                return;

            eyeHeight = Mathf.SmoothDamp(eyeHeight, character.Motor.EyeHeight, ref eyeHeightVelocity, settings.EyeHeightSmoothTime);
            Vector3 position = character.transform.position + Vector3.up * eyeHeight;
            Quaternion rotation = look != null
                ? Quaternion.Euler(look.Pitch, look.Yaw, 0f)
                : character.transform.rotation;
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
