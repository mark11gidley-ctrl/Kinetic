using ParkourTag.Input;
using ParkourTag.Movement;
using UnityEngine;

namespace ParkourTag.Debugging
{
    /// <summary>
    /// Respawns the player at a spawn point on the Respawn input, or when they fall below the kill height.
    /// </summary>
    public sealed class TestCourseRespawn : MonoBehaviour
    {
        const float LevelPitch = 0f;

        [SerializeField] ParkourCharacter character;
        [SerializeField] ParkourInputReader inputReader;
        [SerializeField] MovementDebugOverlay overlay;
        [SerializeField] Transform spawnPoint;
        [SerializeField] float killHeight = -20f;

        void OnEnable()
        {
            if (inputReader != null)
                inputReader.RespawnPressed += Respawn;
        }

        void OnDisable()
        {
            if (inputReader != null)
                inputReader.RespawnPressed -= Respawn;
        }

        void Update()
        {
            if (character.IsInitialized && character.Motor.State.Position.y < killHeight)
                Respawn();
        }

        public void Respawn()
        {
            float yaw = spawnPoint.eulerAngles.y;
            character.Teleport(spawnPoint.position, yaw);
            if (inputReader != null)
                inputReader.SetLook(yaw, LevelPitch);
            if (overlay != null)
                overlay.ResetPeak();
        }
    }
}
