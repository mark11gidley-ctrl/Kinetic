using System;
namespace ParkourTag.Arena
{
    // Host-side combat policy; angles are dot products, times are elapsed seconds.
    public static class ContactRules
    {
        public const float Range=2.2f,AttackCooldown=.85f,AttackCost=18,GuardDrain=12,GuardStartCost=8;
        public static bool InArc(float distance,float facingDot)=>Finite(distance)&&Finite(facingDot)&&distance>=0&&distance<=Range&&facingDot>=.45f;
        public static bool Blocks(bool guarding,float facingDot)=>guarding&&Finite(facingDot)&&facingDot>=.25f;
        public static bool Counter(bool blocks,float guardAge)=>blocks&&Finite(guardAge)&&guardAge>=0&&guardAge<=.18f;
        public static float Impulse(float speed,bool blocked)=>blocked?1.2f:6+Math.Min(3,Math.Max(0,Finite(speed)?speed:0)*.2f);
        static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
    }
}
