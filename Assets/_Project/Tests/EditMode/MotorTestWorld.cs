using System;
using System.Collections.Generic;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParkourTag.Tests
{
    /// <summary>
    /// Builds throwaway collider geometry and a motor for edit-mode tests, and steps it with
    /// scripted input at the production tick rate.
    /// </summary>
    internal sealed class MotorTestWorld : IDisposable
    {
        public const float TickRate = 60f;
        public const float Dt = 1f / TickRate;
        const int IgnoreRaycastLayer = 2;

        readonly List<Object> created = new List<Object>();

        public MovementSettings Settings { get; }
        public ParkourMotor Motor { get; private set; }
        public ref MotorState State => ref Motor.State;
        public HashSet<MovementStateId> Visited { get; } = new HashSet<MovementStateId>();
        public MotorEvents AllEvents { get; private set; }

        public MotorTestWorld()
        {
            Settings = ScriptableObject.CreateInstance<MovementSettings>();
            created.Add(Settings);
        }

        public GameObject Box(Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var box = new GameObject("TestBox");
            box.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            box.transform.localScale = size;
            box.AddComponent<BoxCollider>();
            created.Add(box);
            Physics.SyncTransforms();
            return box;
        }

        /// <summary>Large floor whose top surface is at y = 0.</summary>
        public GameObject Floor() => Box(new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f));

        public ParkourMotor Spawn(Vector3 feet, float yaw = 0f)
        {
            var character = new GameObject("TestCharacter") { layer = IgnoreRaycastLayer };
            var capsule = character.AddComponent<CapsuleCollider>();
            created.Add(character);
            Physics.SyncTransforms();
            Motor = new ParkourMotor(Settings, capsule, feet, yaw);
            return Motor;
        }

        public void Step(MovementInput input, int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                Motor.Simulate(input, Dt);
                Visited.Add(Motor.CurrentState);
                AllEvents |= Motor.Events;
            }
        }

        /// <summary>One tick with <paramref name="pressed"/> as fresh presses, then <paramref name="holdTicks"/> ticks held.</summary>
        public void Press(MovementInput input, InputButtons pressed, int holdTicks = 0)
        {
            input.Pressed = pressed;
            input.Held |= pressed;
            Step(input);
            input.Pressed = InputButtons.None;
            Step(input, holdTicks);
        }

        /// <summary>Steps until <paramref name="condition"/> holds. Returns false on timeout.</summary>
        public bool StepUntil(Func<MotorState, bool> condition, MovementInput input, int maxTicks)
        {
            for (int i = 0; i < maxTicks; i++)
            {
                if (condition(Motor.State))
                    return true;
                Step(input);
            }
            return condition(Motor.State);
        }

        /// <summary>Lets a freshly spawned character fall onto the ground and settle.</summary>
        public void Settle(int ticks = 30) => Step(default, ticks);

        public static MovementInput Hold(float forward = 0f, float strafe = 0f, InputButtons held = InputButtons.None, float yaw = 0f)
        {
            return new MovementInput { Move = new Vector2(strafe, forward), Yaw = yaw, Held = held };
        }

        public void Dispose()
        {
            foreach (Object obj in created)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            created.Clear();
        }
    }
}
