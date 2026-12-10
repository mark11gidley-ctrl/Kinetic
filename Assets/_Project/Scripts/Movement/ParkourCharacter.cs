using System;
using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>
    /// Scene-side owner of a <see cref="ParkourMotor"/>. Offline it runs the motor on a fixed tick
    /// from its input source and interpolates the transform between ticks. When networked, the
    /// network layer turns off local simulation and calls <see cref="SimulateTick"/> itself.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class ParkourCharacter : MonoBehaviour
    {
        [SerializeField] MovementSettings settings;
        [SerializeField] SimulationSettings simulation;
        [Tooltip("Component implementing IMovementInputSource, e.g. ParkourInputReader.")]
        [SerializeField] MonoBehaviour inputSource;
        [SerializeField] bool simulateLocally = true;

        ParkourMotor motor;
        CapsuleCollider capsule;
        IMovementInputSource source;
        float accumulator;
        Vector3 previousPosition;
        float colliderHeight = -1f;

        /// <summary>Raised after each simulated tick that produced events. Not raised while re-simulating.</summary>
        public event Action<MotorEvents> MotorEventsRaised;

        public ParkourMotor Motor => motor;
        public MovementSettings Settings => settings;
        public bool IsInitialized => motor != null;

        /// <summary>Fraction (0-1) of the way from the previous tick to the current one.</summary>
        public float InterpolationAlpha { get; private set; }

        public bool SimulateLocally
        {
            get => simulateLocally;
            set => simulateLocally = value;
        }

        void Awake()
        {
            capsule = GetComponent<CapsuleCollider>();
            if (settings != null && simulation != null)
                Initialize();
        }

        /// <summary>Configures a character created from code (tests, spawning) before it first updates.</summary>
        public void Configure(MovementSettings movementSettings, SimulationSettings simulationSettings, IMovementInputSource movementInput)
        {
            settings = movementSettings;
            simulation = simulationSettings;
            source = movementInput;
            if (capsule == null)
                capsule = GetComponent<CapsuleCollider>();
            Initialize();
        }

        void Initialize()
        {
            if (source == null)
                source = inputSource as IMovementInputSource;
            motor = new ParkourMotor(settings, capsule, transform.position, transform.eulerAngles.y);
            previousPosition = transform.position;
            SyncCollider();
        }

        void Update()
        {
            if (motor == null || !simulateLocally || source == null)
                return;

            float tickDelta = simulation.TickDelta;
            accumulator += Time.deltaTime;
            int ticks = 0;
            while (accumulator >= tickDelta && ticks < simulation.MaxTicksPerFrame)
            {
                SimulateTick(source.ConsumeTickInput(), tickDelta);
                accumulator -= tickDelta;
                ticks++;
            }

            if (ticks == simulation.MaxTicksPerFrame)
                accumulator = Mathf.Min(accumulator, tickDelta);

            InterpolationAlpha = accumulator / tickDelta;
            ApplyPresentation();
        }

        /// <summary>Runs one tick of simulation and raises its events.</summary>
        public void SimulateTick(in MovementInput input, float dt, bool raiseEvents = true)
        {
            previousPosition = motor.State.Position;
            motor.Simulate(input, dt);
            SyncCollider();
            if (raiseEvents && motor.Events != MotorEvents.None)
                MotorEventsRaised?.Invoke(motor.Events);
        }

        /// <summary>Moves the rendered transform to the interpolated simulation pose.</summary>
        public void ApplyPresentation()
        {
            ref MotorState s = ref motor.State;
            transform.SetPositionAndRotation(
                Vector3.Lerp(previousPosition, s.Position, InterpolationAlpha),
                Quaternion.Euler(0f, s.Yaw, 0f));
        }

        public void Teleport(Vector3 position, float yaw)
        {
            motor.Teleport(position, yaw);
            previousPosition = position;
            accumulator = 0f;
            InterpolationAlpha = 0f;
            SyncCollider();
            ApplyPresentation();
        }

        /// <summary>Keeps the hit capsule (used for tags) matching the simulated capsule height.</summary>
        void SyncCollider()
        {
            float height = motor.State.CapsuleHeight;
            if (Mathf.Approximately(height, colliderHeight))
                return;
            colliderHeight = height;
            capsule.radius = settings.Capsule.Radius;
            capsule.height = height;
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
        }
    }
}
