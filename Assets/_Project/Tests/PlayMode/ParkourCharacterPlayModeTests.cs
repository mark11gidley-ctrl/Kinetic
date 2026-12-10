using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;
using UnityEngine.TestTools;

namespace ParkourTag.Tests
{
    /// <summary>
    /// Runs the real ParkourCharacter MonoBehaviour through the player loop: fixed-tick
    /// accumulation, interpolation, collider sync and event raising.
    /// </summary>
    public sealed class ParkourCharacterPlayModeTests
    {
        const float SettleSeconds = 0.5f;
        const float RunSeconds = 1.5f;
        const float MinRunDistance = 5f;
        const float SpeedTolerance = 0.5f;
        const int IgnoreRaycastLayer = 2;

        sealed class ScriptedInput : IMovementInputSource
        {
            public MovementInput Next;

            public MovementInput ConsumeTickInput()
            {
                MovementInput input = Next;
                Next.Pressed = InputButtons.None;
                return input;
            }
        }

        readonly List<Object> created = new List<Object>();
        ParkourCharacter character;
        ScriptedInput input;
        MotorEvents raisedEvents;

        [SetUp]
        public void SetUp()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(200f, 1f, 200f);
            created.Add(floor);

            var movement = ScriptableObject.CreateInstance<MovementSettings>();
            var simulation = ScriptableObject.CreateInstance<SimulationSettings>();
            created.Add(movement);
            created.Add(simulation);

            var go = new GameObject("PlayModeCharacter");
            go.SetActive(false);
            go.layer = IgnoreRaycastLayer;
            go.transform.position = new Vector3(0f, 0.5f, 0f);
            go.AddComponent<CapsuleCollider>();
            character = go.AddComponent<ParkourCharacter>();
            input = new ScriptedInput();
            character.Configure(movement, simulation, input);
            character.MotorEventsRaised += e => raisedEvents |= e;
            go.SetActive(true);
            created.Add(go);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created)
            {
                if (obj != null)
                    Object.Destroy(obj);
            }
            created.Clear();
        }

        [UnityTest]
        public IEnumerator Character_Spawned_SettlesOnFloorAndRunsForward()
        {
            yield return new WaitForSeconds(SettleSeconds);
            Assert.AreEqual(MovementStateId.Grounded, character.Motor.CurrentState);

            input.Next = new MovementInput { Move = Vector2.up, Held = InputButtons.Sprint };
            float startZ = character.transform.position.z;
            yield return new WaitForSeconds(RunSeconds);

            Assert.Greater(character.transform.position.z, startZ + MinRunDistance);
            Assert.That(character.Motor.State.HorizontalSpeed,
                Is.EqualTo(character.Settings.Ground.SprintSpeed).Within(SpeedTolerance));
        }

        [UnityTest]
        public IEnumerator Jump_RaisesJumpedAndLandedEvents()
        {
            yield return new WaitForSeconds(SettleSeconds);
            raisedEvents = MotorEvents.None;

            input.Next = new MovementInput { Held = InputButtons.Jump, Pressed = InputButtons.Jump };
            yield return new WaitForSeconds(RunSeconds);

            Assert.IsTrue((raisedEvents & MotorEvents.Jumped) != 0);
            Assert.IsTrue((raisedEvents & MotorEvents.Landed) != 0);
        }
    }
}
