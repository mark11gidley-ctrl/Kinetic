using NUnit.Framework;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;

namespace ParkourTag.Tests
{
    /// <summary>
    /// Edit-mode tests for the movement FSM. Each test builds its own geometry against the
    /// default MovementSettings, so they also guard the default tuning.
    /// </summary>
    public sealed class MovementStateMachineTests
    {
        const float SpeedTolerance = 0.1f;
        const float HeightTolerance = 0.1f;
        const int OneSecond = 60;
        const int TwoSeconds = 120;
        const int ThreeSeconds = 180;

        MotorTestWorld world;

        [SetUp]
        public void SetUp() => world = new MotorTestWorld();

        [TearDown]
        public void TearDown() => world.Dispose();

        static MovementInput Forward(float amount = 1f) => MotorTestWorld.Hold(forward: amount);

        static MovementInput Sprint() => MotorTestWorld.Hold(forward: 1f, held: InputButtons.Sprint);

        // ------------------------------------------------------------------ Ground

        [Test]
        public void Spawn_AboveFloor_LandsAndBecomesGrounded()
        {
            world.Floor();
            world.Spawn(new Vector3(0f, 0.5f, 0f));

            world.Settle();

            Assert.AreEqual(MovementStateId.Grounded, world.Motor.CurrentState);
            Assert.That(world.State.Position.y, Is.EqualTo(0f).Within(HeightTolerance));
        }

        [Test]
        public void Walk_HoldForward_ReachesWalkSpeedAndNoMore()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();

            world.Step(Forward(), ThreeSeconds);

            Assert.That(world.State.HorizontalSpeed, Is.EqualTo(world.Settings.Ground.WalkSpeed).Within(SpeedTolerance));
            Assert.Greater(world.State.Position.z, 1f, "Should move along +Z at yaw 0.");
        }

        [Test]
        public void Sprint_HoldSprintForward_ReachesSprintSpeed()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();

            world.Step(Sprint(), ThreeSeconds);

            Assert.That(world.State.HorizontalSpeed, Is.EqualTo(world.Settings.Ground.SprintSpeed).Within(SpeedTolerance));
            Assert.IsTrue(world.State.Sprinting);
        }

        [Test]
        public void ReleaseInput_WhileRunning_StopsQuickly()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();
            world.Step(Sprint(), OneSecond);

            world.Step(default, OneSecond);

            Assert.That(world.State.HorizontalSpeed, Is.LessThan(SpeedTolerance));
        }

        // ------------------------------------------------------------------ Jumping

        [Test]
        public void Jump_HeldFully_ReachesConfiguredHeight()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();
            float startY = world.State.Position.y;

            float peak = JumpAndMeasurePeak(holdTicks: OneSecond);

            Assert.That(peak - startY, Is.EqualTo(world.Settings.Jump.Height).Within(HeightTolerance));
        }

        [Test]
        public void Jump_ReleasedEarly_IsLowerThanFullJump()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();
            float startY = world.State.Position.y;

            float peak = JumpAndMeasurePeak(holdTicks: 0);

            Assert.Less(peak - startY, world.Settings.Jump.Height * 0.75f);
            Assert.Greater(peak - startY, world.Settings.Jump.Height * 0.2f, "A tapped jump must still leave the ground.");
        }

        /// <summary>Presses jump, holds it for <paramref name="holdTicks"/>, and records the highest point reached.</summary>
        float JumpAndMeasurePeak(int holdTicks)
        {
            MovementInput held = MotorTestWorld.Hold(held: InputButtons.Jump);
            MovementInput pressed = held;
            pressed.Pressed = InputButtons.Jump;

            world.Step(pressed);
            float peak = world.State.Position.y;
            for (int i = 0; i < TwoSeconds; i++)
            {
                world.Step(i < holdTicks ? held : default);
                peak = Mathf.Max(peak, world.State.Position.y);
            }
            return peak;
        }

        [Test]
        public void CoyoteTime_JumpJustAfterWalkingOffLedge_StillJumps()
        {
            BuildLedgeAndWalkOff();
            world.Step(Forward(), 2);

            world.Press(Forward(), InputButtons.Jump);

            Assert.IsTrue((world.Motor.Events & MotorEvents.Jumped) != 0);
            Assert.Greater(world.State.Velocity.y, 0f);
        }

        [Test]
        public void CoyoteTime_JumpLongAfterLeavingLedge_DoesNotJump()
        {
            BuildLedgeAndWalkOff();
            int lateTicks = Mathf.CeilToInt(world.Settings.Jump.CoyoteTime * MotorTestWorld.TickRate) + 6;
            world.Step(Forward(), lateTicks);

            world.Press(Forward(), InputButtons.Jump);

            Assert.Less(world.State.Velocity.y, 0f);
        }

        void BuildLedgeAndWalkOff()
        {
            const float platformTop = 3f;
            world.Floor();
            world.Box(new Vector3(0f, platformTop * 0.5f, -5f), new Vector3(4f, platformTop, 10f));
            world.Spawn(new Vector3(0f, platformTop + 0.05f, -1.5f));
            world.Settle();
            Assert.AreEqual(MovementStateId.Grounded, world.Motor.CurrentState, "Precondition: standing on platform.");

            bool walkedOff = world.StepUntil(s => !s.Grounded, Forward(), TwoSeconds);
            Assert.IsTrue(walkedOff, "Precondition: walked off the platform edge.");
        }

        [Test]
        public void JumpBuffer_PressedJustBeforeLanding_JumpsOnTouchdown()
        {
            world.Floor();
            world.Spawn(new Vector3(0f, 2f, 0f));
            bool nearGround = world.StepUntil(s => s.Position.y < 0.4f, default, TwoSeconds);
            Assert.IsTrue(nearGround);
            Assert.IsFalse(world.State.Grounded, "Precondition: still airborne when jump is pressed.");

            world.Press(MotorTestWorld.Hold(), InputButtons.Jump, holdTicks: 10);

            Assert.IsTrue((world.AllEvents & MotorEvents.Landed) != 0, "Should have landed.");
            Assert.IsTrue((world.AllEvents & MotorEvents.Jumped) != 0, "Buffered jump should fire on landing.");
            Assert.Greater(world.State.Position.y, 0.2f);
        }

        // ------------------------------------------------------------------ Slide

        [Test]
        public void Slide_CrouchWhileSprinting_EntersSlideWithBoost()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();
            world.Step(Sprint(), TwoSeconds);

            world.Press(MotorTestWorld.Hold(forward: 1f, held: InputButtons.Sprint), InputButtons.Crouch);

            Assert.AreEqual(MovementStateId.Slide, world.Motor.CurrentState);
            Assert.Greater(world.State.HorizontalSpeed, world.Settings.Ground.SprintSpeed + 1f);
            Assert.AreEqual(world.Settings.Capsule.CrouchHeight, world.State.CapsuleHeight);
        }

        [Test]
        public void Slide_Downhill_GainsSpeed()
        {
            const float slopeDegrees = 15f;
            Quaternion tilt = Quaternion.Euler(slopeDegrees, 0f, 0f);
            world.Box(Vector3.zero, new Vector3(20f, 1f, 200f), tilt);
            Vector3 topCenter = tilt * Vector3.up * 0.5f;
            world.Spawn(topCenter + Vector3.up * 0.1f);
            world.Settle();
            Assert.AreEqual(MovementStateId.Grounded, world.Motor.CurrentState, "Precondition: standing on slope.");

            world.Step(Sprint(), OneSecond);
            world.Press(Sprint(), InputButtons.Crouch);
            Assert.AreEqual(MovementStateId.Slide, world.Motor.CurrentState);
            float entrySpeed = world.State.HorizontalSpeed;

            world.Step(MotorTestWorld.Hold(forward: 1f, held: InputButtons.Crouch), OneSecond);

            Assert.AreEqual(MovementStateId.Slide, world.Motor.CurrentState);
            Assert.Greater(world.State.HorizontalSpeed, entrySpeed);
        }

        [Test]
        public void SlideHop_JumpOutOfSlide_KeepsMomentumAndIncreasesChain()
        {
            world.Floor();
            world.Spawn(Vector3.zero);
            world.Settle();
            world.Step(Sprint(), TwoSeconds);
            world.Press(Sprint(), InputButtons.Crouch);
            float slideSpeed = world.State.HorizontalSpeed;

            world.Press(MotorTestWorld.Hold(forward: 1f, held: InputButtons.Crouch), InputButtons.Jump);

            Assert.AreEqual(MovementStateId.Airborne, world.Motor.CurrentState);
            Assert.IsTrue((world.Motor.Events & MotorEvents.SlideHopped) != 0);
            Assert.GreaterOrEqual(world.State.HorizontalSpeed, slideSpeed - SpeedTolerance);
            Assert.AreEqual(1, world.State.ChainCount);
        }

        // ------------------------------------------------------------------ Walls

        [Test]
        public void WallRun_JumpAlongsideWall_StartsWallRun_ThenWallJumpPushesAway()
        {
            world.Floor();
            world.Box(new Vector3(1.25f, 2.5f, 10f), new Vector3(0.5f, 5f, 40f));
            world.Spawn(new Vector3(0.4f, 0f, 0f));
            world.Settle();
            world.Step(Sprint(), OneSecond);

            world.Press(Sprint(), InputButtons.Jump);
            bool running = world.StepUntil(s => s.StateId == MovementStateId.WallRun, Sprint(), OneSecond);

            Assert.IsTrue(running, "Should start a wall run.");
            Assert.AreEqual(1, world.State.WallSide, "Wall is on the right.");

            world.Press(Sprint(), InputButtons.Jump);

            Assert.AreEqual(MovementStateId.Airborne, world.Motor.CurrentState);
            Assert.IsTrue((world.AllEvents & MotorEvents.WallJumped) != 0);
            Assert.Less(world.State.Velocity.x, 0f, "Wall jump pushes away from the wall (-X).");
            Assert.Greater(world.State.Velocity.y, 0f);
        }

        [Test]
        public void WallClimb_RunAtWallAndJump_ClimbsThenMantles()
        {
            world.Floor();
            const float wallFaceZ = 5f;
            const float jumpGap = 0.3f;
            world.Box(new Vector3(0f, 1.6f, wallFaceZ + 1f), new Vector3(5f, 3.2f, 2f));
            world.Spawn(Vector3.zero);
            world.Settle();

            float jumpZ = wallFaceZ - world.Settings.Capsule.Radius - jumpGap;
            world.StepUntil(s => s.Position.z > jumpZ, Sprint(), TwoSeconds);
            world.Press(Sprint(), InputButtons.Jump);
            world.StepUntil(s => s.StateId == MovementStateId.Grounded && s.Position.y > 3f, Sprint(), TwoSeconds);

            Assert.That(world.Visited, Has.Member(MovementStateId.WallClimb));
            Assert.That(world.Visited, Has.Member(MovementStateId.Mantle));
            Assert.That(world.State.Position.y, Is.EqualTo(3.2f).Within(HeightTolerance));
        }

        // ------------------------------------------------------------------ Vault, mantle, ledge

        [Test]
        public void Vault_SprintAtLowThinObstacle_VaultsOverAndKeepsSpeed()
        {
            const float fenceZ = 8f;
            world.Floor();
            world.Box(new Vector3(0f, 0.5f, fenceZ), new Vector3(4f, 1f, 0.3f));
            world.Spawn(Vector3.zero);
            world.Settle();

            world.StepUntil(s => s.Position.z > fenceZ + 1f && s.StateId == MovementStateId.Grounded, Sprint(), ThreeSeconds);

            Assert.That(world.Visited, Has.Member(MovementStateId.Vault));
            Assert.Greater(world.State.Position.z, fenceZ + 1f);
            Assert.Greater(world.State.HorizontalSpeed, world.Settings.Ground.WalkSpeed);
        }

        [Test]
        public void Vault_ObstacleTooTall_DoesNotVault()
        {
            world.Floor();
            world.Box(new Vector3(0f, 1f, 6f), new Vector3(4f, 2f, 0.3f));
            world.Spawn(Vector3.zero);
            world.Settle();

            world.Step(Sprint(), TwoSeconds);

            Assert.IsFalse(world.Visited.Contains(MovementStateId.Vault));
            Assert.Less(world.State.Position.z, 6f);
        }

        [Test]
        public void Mantle_DeepLowCrate_StepsUpOntoIt()
        {
            world.Floor();
            world.Box(new Vector3(0f, 0.6f, 6f), new Vector3(4f, 1.2f, 4f));
            world.Spawn(Vector3.zero);
            world.Settle();

            world.StepUntil(s => s.StateId == MovementStateId.Grounded && s.Position.y > 1f, Forward(), ThreeSeconds);

            Assert.That(world.Visited, Has.Member(MovementStateId.Mantle));
            Assert.That(world.State.Position.y, Is.EqualTo(1.2f).Within(HeightTolerance));
        }

        [Test]
        public void LedgeHang_JumpAtTallWall_GrabsShimmiesAndPullsUp()
        {
            // Forward input below the wall-climb threshold but above the mantle threshold: a plain jump-grab.
            const float grabForward = 0.4f;
            const float wallTop = 3.2f;
            world.Floor();
            world.Box(new Vector3(0f, wallTop * 0.5f, 2f), new Vector3(6f, wallTop, 2f));
            world.Spawn(new Vector3(0f, 0f, 0.5f));
            world.Settle();

            MovementInput jumpTowardWall = MotorTestWorld.Hold(forward: grabForward, held: InputButtons.Jump);
            world.Press(jumpTowardWall, InputButtons.Jump);
            bool hanging = world.StepUntil(s => s.StateId == MovementStateId.LedgeHang, jumpTowardWall, OneSecond);
            Assert.IsTrue(hanging, "Should grab the ledge near the jump apex.");

            world.Step(default, Mathf.CeilToInt(world.Settings.Ledge.SnapDuration * MotorTestWorld.TickRate) + 1);
            float startX = world.State.Position.x;
            world.Step(MotorTestWorld.Hold(strafe: 1f), OneSecond / 2);
            Assert.AreEqual(MovementStateId.LedgeHang, world.Motor.CurrentState);
            Assert.Greater(world.State.Position.x, startX + 0.5f, "Shimmy right along the ledge.");

            world.Press(MotorTestWorld.Hold(), InputButtons.Jump);
            world.StepUntil(s => s.StateId == MovementStateId.Grounded, default, TwoSeconds);
            Assert.That(world.State.Position.y, Is.EqualTo(wallTop).Within(HeightTolerance));
            Assert.IsTrue((world.AllEvents & MotorEvents.PulledUp) != 0);
        }

        // ------------------------------------------------------------------ Landing

        [Test]
        public void HardLanding_WithoutRoll_Staggers()
        {
            world.Floor();
            world.Spawn(new Vector3(0f, 6f, 0f));

            world.StepUntil(s => s.Grounded, default, TwoSeconds);
            world.Step(default);

            Assert.That(world.Visited, Has.Member(MovementStateId.Stagger));
            Assert.IsFalse(world.Visited.Contains(MovementStateId.Roll));
        }

        [Test]
        public void HardLanding_WithTimedCrouch_Rolls()
        {
            world.Floor();
            world.Spawn(new Vector3(0f, 6f, 0f));
            world.StepUntil(s => s.Position.y < 1.5f, default, TwoSeconds);

            world.Press(MotorTestWorld.Hold(), InputButtons.Crouch);
            world.StepUntil(s => s.Grounded, MotorTestWorld.Hold(held: InputButtons.Crouch), OneSecond);
            world.Step(default);

            Assert.That(world.Visited, Has.Member(MovementStateId.Roll));
            Assert.IsFalse(world.Visited.Contains(MovementStateId.Stagger));
        }

        // ------------------------------------------------------------------ Chaining and determinism

        [Test]
        public void ChainBonus_DecaysPerLinkAndRespectsCap()
        {
            world.Spawn(new Vector3(0f, 100f, 0f));
            ChainSettings chain = world.Settings.Chain;
            const float startSpeed = 10f;
            const float bonus = 1f;
            world.State.Velocity = new Vector3(startSpeed, 0f, 0f);

            world.Motor.ApplyChainBonus(bonus);
            Assert.AreEqual(1, world.State.ChainCount);
            Assert.That(world.State.HorizontalSpeed, Is.EqualTo(startSpeed + bonus).Within(1e-4f));

            world.Motor.ApplyChainBonus(bonus);
            Assert.AreEqual(2, world.State.ChainCount);
            Assert.That(world.State.HorizontalSpeed, Is.EqualTo(startSpeed + bonus + bonus * chain.Decay).Within(1e-4f));

            world.State.Velocity = new Vector3(chain.MaxSpeed - 0.1f, 0f, 0f);
            world.Motor.ApplyChainBonus(bonus);
            Assert.That(world.State.HorizontalSpeed, Is.EqualTo(chain.MaxSpeed).Within(1e-4f));
        }

        [Test]
        public void Simulation_SameInputsFromSameState_IsDeterministic()
        {
            world.Floor();
            world.Box(new Vector3(0f, 0.5f, 10f), new Vector3(4f, 1f, 0.3f));
            world.Box(new Vector3(1.25f, 2.5f, 25f), new Vector3(0.5f, 5f, 20f));
            world.Spawn(Vector3.zero);
            world.Settle();
            MotorState initial = world.State;

            MotorState first = RunScript();
            world.Motor.SetState(initial);
            MotorState second = RunScript();

            Assert.AreEqual(first.StateId, second.StateId);
            Assert.AreEqual(first.Position.x, second.Position.x);
            Assert.AreEqual(first.Position.y, second.Position.y);
            Assert.AreEqual(first.Position.z, second.Position.z);
            Assert.AreEqual(first.Velocity.x, second.Velocity.x);
            Assert.AreEqual(first.Velocity.y, second.Velocity.y);
            Assert.AreEqual(first.Velocity.z, second.Velocity.z);
        }

        MotorState RunScript()
        {
            const int totalTicks = 300;
            const int jumpEvery = 45;
            const int crouchEvery = 70;
            for (int tick = 0; tick < totalTicks; tick++)
            {
                MovementInput input = Sprint();
                input.Yaw = Mathf.Sin(tick * 0.05f) * 10f;
                if (tick % jumpEvery == 0)
                {
                    input.Pressed |= InputButtons.Jump;
                    input.Held |= InputButtons.Jump;
                }
                if (tick % crouchEvery == 0)
                {
                    input.Pressed |= InputButtons.Crouch;
                    input.Held |= InputButtons.Crouch;
                }
                world.Step(input);
            }
            return world.State;
        }
    }
}
