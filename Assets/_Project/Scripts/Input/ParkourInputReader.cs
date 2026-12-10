using System;
using ParkourTag.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParkourTag.Input
{
    /// <summary>
    /// Reads the local player's devices every frame. Look is applied per frame for responsiveness;
    /// button presses are latched until the next simulation tick consumes them so none are lost
    /// between fixed ticks.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class ParkourInputReader : MonoBehaviour, IMovementInputSource, ILookSource
    {
        public const string PlayerMapName = "Player";
        public const string MoveActionName = "Move";
        public const string LookMouseActionName = "LookMouse";
        public const string LookStickActionName = "LookStick";
        public const string JumpActionName = "Jump";
        public const string SprintActionName = "Sprint";
        public const string CrouchActionName = "Crouch";
        public const string AbilityActionName = "Ability";
        public const string PauseActionName = "Pause";
        public const string RespawnActionName = "Respawn";
        public const string ToggleDebugActionName = "ToggleDebug";

        const float FullCircleDegrees = 360f;

        [SerializeField] InputActionAsset actions;
        [SerializeField] InputTuning tuning;
        [SerializeField] bool lockCursorOnEnable = true;

        InputActionMap playerMap;
        InputAction move, lookMouse, lookStick, jump, sprint, crouch, ability, pause, respawn, toggleDebug;

        float yaw;
        float pitch;
        bool sprintToggled;
        bool inputEnabled = true;
        InputButtons pendingPressed;

        public event Action PausePressed;
        public event Action RespawnPressed;
        public event Action ToggleDebugPressed;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public InputActionAsset Actions => actions;
        public InputTuning Tuning => tuning;
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        void Awake()
        {
            playerMap = actions.FindActionMap(PlayerMapName, true);
            move = playerMap.FindAction(MoveActionName, true);
            lookMouse = playerMap.FindAction(LookMouseActionName, true);
            lookStick = playerMap.FindAction(LookStickActionName, true);
            jump = playerMap.FindAction(JumpActionName, true);
            sprint = playerMap.FindAction(SprintActionName, true);
            crouch = playerMap.FindAction(CrouchActionName, true);
            ability = playerMap.FindAction(AbilityActionName, true);
            pause = playerMap.FindAction(PauseActionName, true);
            respawn = playerMap.FindAction(RespawnActionName, true);
            toggleDebug = playerMap.FindAction(ToggleDebugActionName, true);

            RebindStorage.Load(actions, tuning.RebindPrefsKey);
            yaw = transform.eulerAngles.y;
        }

        void OnEnable()
        {
            playerMap.Enable();
            if (lockCursorOnEnable)
                SetCursorLocked(true);
        }

        void OnDisable()
        {
            playerMap.Disable();
            pendingPressed = InputButtons.None;
        }

        void Update()
        {
            if (pause.WasPressedThisFrame())
            {
                SetCursorLocked(!CursorLocked);
                PausePressed?.Invoke();
            }

            if (toggleDebug.WasPressedThisFrame())
                ToggleDebugPressed?.Invoke();

            if (!inputEnabled || !CursorLocked)
                return;

            if (respawn.WasPressedThisFrame())
                RespawnPressed?.Invoke();

            UpdateLook(Time.unscaledDeltaTime);
            LatchPresses();
        }

        void UpdateLook(float deltaTime)
        {
            Vector2 mouseDelta = lookMouse.ReadValue<Vector2>() * tuning.MouseSensitivity;

            Vector2 stick = lookStick.ReadValue<Vector2>();
            float deflection = Mathf.Clamp01(stick.magnitude);
            Vector2 stickDelta = deflection > 0f
                ? stick / deflection * (tuning.GamepadResponse.Evaluate(deflection) * tuning.GamepadSensitivity * deltaTime)
                : Vector2.zero;

            Vector2 delta = mouseDelta + stickDelta;
            float pitchSign = tuning.InvertY ? 1f : -1f;
            yaw = Mathf.Repeat(yaw + delta.x, FullCircleDegrees);
            pitch = Mathf.Clamp(pitch + delta.y * pitchSign, tuning.MinPitch, tuning.MaxPitch);
        }

        void LatchPresses()
        {
            if (jump.WasPressedThisFrame()) pendingPressed |= InputButtons.Jump;
            if (crouch.WasPressedThisFrame()) pendingPressed |= InputButtons.Crouch;
            if (ability.WasPressedThisFrame()) pendingPressed |= InputButtons.Ability;
            if (sprint.WasPressedThisFrame())
            {
                pendingPressed |= InputButtons.Sprint;
                if (tuning.ToggleSprint)
                    sprintToggled = !sprintToggled;
            }
        }

        public MovementInput ConsumeTickInput()
        {
            if (!inputEnabled || !CursorLocked)
                return new MovementInput { Yaw = yaw, Pitch = pitch };

            Vector2 moveValue = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);

            if (tuning.ToggleSprint && moveValue.y < tuning.ToggleSprintCancelForward)
                sprintToggled = false;

            InputButtons held = InputButtons.None;
            if (jump.IsPressed()) held |= InputButtons.Jump;
            if (crouch.IsPressed()) held |= InputButtons.Crouch;
            if (ability.IsPressed()) held |= InputButtons.Ability;
            if (tuning.ToggleSprint ? sprintToggled : sprint.IsPressed()) held |= InputButtons.Sprint;

            var input = new MovementInput
            {
                Move = moveValue,
                Yaw = yaw,
                Pitch = pitch,
                Held = held,
                Pressed = pendingPressed,
            };
            pendingPressed = InputButtons.None;
            return input;
        }

        /// <summary>Overrides the look direction, e.g. after a respawn.</summary>
        public void SetLook(float newYaw, float newPitch)
        {
            yaw = Mathf.Repeat(newYaw, FullCircleDegrees);
            pitch = Mathf.Clamp(newPitch, tuning.MinPitch, tuning.MaxPitch);
        }

        /// <summary>Blocks gameplay input, e.g. while a menu is open.</summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled)
                pendingPressed = InputButtons.None;
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
