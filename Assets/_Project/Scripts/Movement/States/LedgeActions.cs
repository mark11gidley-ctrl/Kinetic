using ParkourTag.Core;
using UnityEngine;

namespace ParkourTag.Movement
{
    /// <summary>Shared decision: a found ledge becomes a mantle (low) or a hang (high).</summary>
    internal static class LedgeActions
    {
        public static bool TryMantleOrHang(ParkourMotor motor, in LedgeInfo ledge, bool requireFalling, in MovementInput input)
        {
            ref MotorState s = ref motor.State;
            MovementSettings settings = motor.Settings;

            if (ledge.Height <= settings.Mantle.MaxHeight)
            {
                if (!ParkourSensors.TryPlanClimbOnto(motor, ledge, settings.Mantle.Duration, out TraversalPlan plan))
                    return false;
                motor.BeginTraversal(plan, MovementStateId.Mantle, input);
                return true;
            }

            if (s.LedgeCooldown > 0f)
                return false;
            if (requireFalling && s.Velocity.y > settings.Ledge.MaxRiseSpeed)
                return false;
            if (!ParkourSensors.TryGetHangPosition(motor, ledge, out Vector3 hangFeet))
                return false;

            s.LedgePoint = ledge.EdgePoint;
            s.WallNormal = ledge.Normal;
            s.TraverseStart = s.Position;
            s.TraverseEnd = hangFeet;
            motor.ChangeState(MovementStateId.LedgeHang, input);
            return true;
        }
    }
}
