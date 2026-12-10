using System.Text;
using ParkourTag.Input;
using ParkourTag.Movement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ParkourTag.Debugging
{
    /// <summary>
    /// UI Toolkit overlay showing the movement FSM state, speeds, flags and timers.
    /// Refreshes at a fixed rate (not every frame) to keep string building off the hot path.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MovementDebugOverlay : MonoBehaviour
    {
        const int TextCapacity = 512;
        const int RecentEventsShown = 4;
        const float PanelPadding = 8f;
        const float PanelMargin = 12f;
        const float FontSize = 14f;
        const float BackgroundAlpha = 0.65f;

        [SerializeField] ParkourCharacter character;
        [SerializeField] ParkourInputReader inputReader;
        [SerializeField] bool visibleOnStart = true;
        [Tooltip("Text refreshes per second.")]
        [SerializeField, Min(1f)] float refreshRate = 10f;

        readonly StringBuilder text = new StringBuilder(TextCapacity);
        readonly MotorEvents[] recentEvents = new MotorEvents[RecentEventsShown];
        int recentEventIndex;
        Label label;
        float nextRefreshTime;
        float peakSpeed;
        bool visible;

        void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            label = new Label();
            label.style.position = Position.Absolute;
            label.style.left = PanelMargin;
            label.style.top = PanelMargin;
            label.style.paddingLeft = PanelPadding;
            label.style.paddingRight = PanelPadding;
            label.style.paddingTop = PanelPadding;
            label.style.paddingBottom = PanelPadding;
            label.style.fontSize = FontSize;
            label.style.color = Color.white;
            label.style.backgroundColor = new Color(0f, 0f, 0f, BackgroundAlpha);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.pickingMode = PickingMode.Ignore;
            root.Add(label);
            SetVisible(visibleOnStart);

            if (inputReader != null)
                inputReader.ToggleDebugPressed += Toggle;
            if (character != null)
                character.MotorEventsRaised += RecordEvents;
        }

        void OnDisable()
        {
            if (inputReader != null)
                inputReader.ToggleDebugPressed -= Toggle;
            if (character != null)
                character.MotorEventsRaised -= RecordEvents;
            label?.RemoveFromHierarchy();
        }

        void Toggle() => SetVisible(!visible);

        void SetVisible(bool show)
        {
            visible = show;
            label.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void RecordEvents(MotorEvents events)
        {
            events &= ~MotorEvents.StateChanged;
            if (events == MotorEvents.None)
                return;
            recentEvents[recentEventIndex] = events;
            recentEventIndex = (recentEventIndex + 1) % RecentEventsShown;
        }

        void Update()
        {
            if (!visible || character == null || !character.IsInitialized)
                return;

            ref MotorState s = ref character.Motor.State;
            peakSpeed = Mathf.Max(peakSpeed, s.HorizontalSpeed);

            if (Time.unscaledTime < nextRefreshTime)
                return;
            nextRefreshTime = Time.unscaledTime + 1f / refreshRate;

            text.Clear();
            text.Append("STATE   ").Append(s.StateId).Append("  (").Append(s.StateTime.ToString("0.00")).Append("s)\n");
            text.Append("SPEED   ").Append(s.HorizontalSpeed.ToString("0.0")).Append(" m/s   peak ").Append(peakSpeed.ToString("0.0")).Append('\n');
            text.Append("VERT    ").Append(s.Velocity.y.ToString("0.0")).Append(" m/s\n");
            text.Append("GROUND  ").Append(s.Grounded ? "yes" : "no")
                .Append("   slope ").Append(Vector3.Angle(s.GroundNormal, Vector3.up).ToString("0")).Append("°\n");
            text.Append("WALL    side ").Append(s.WallSide)
                .Append("   climbUsed ").Append(s.WallClimbUsed ? "yes" : "no")
                .Append("   wallCoyote ").Append(s.WallCoyoteAvailable ? "yes" : "no").Append('\n');
            text.Append("FLAGS   ").Append(s.Crouched ? "crouch " : string.Empty).Append(s.Sprinting ? "sprint " : string.Empty)
                .Append("h=").Append(s.CapsuleHeight.ToString("0.0")).Append('\n');
            text.Append("CHAIN   x").Append(s.ChainCount).Append("   window ").Append(s.ChainTimer.ToString("0.00")).Append('\n');
            text.Append("TIMERS  jumpBuf ").Append(s.JumpBufferTimer.ToString("0.00"))
                .Append("  roll ").Append(s.RollInputTimer.ToString("0.00"))
                .Append("  slideCd ").Append(s.SlideCooldown.ToString("0.00")).Append('\n');
            text.Append("LAST IMPACT ").Append(s.LastImpactSpeed.ToString("0.0")).Append(" m/s\n");
            text.Append("EVENTS");
            for (int i = 1; i <= RecentEventsShown; i++)
            {
                MotorEvents e = recentEvents[(recentEventIndex - i + RecentEventsShown) % RecentEventsShown];
                if (e != MotorEvents.None)
                    text.Append("\n  ").Append(e);
            }
            text.Append("\n\n[F3] toggle   [R] respawn   [Esc] cursor");

            label.text = text.ToString();
        }

        /// <summary>Clears the peak-speed readout (e.g. on respawn).</summary>
        public void ResetPeak() => peakSpeed = 0f;
    }
}
