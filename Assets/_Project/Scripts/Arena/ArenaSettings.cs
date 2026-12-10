using UnityEngine;
namespace ParkourTag.Arena
{
    [CreateAssetMenu(menuName="Parkour Tag/Arena Settings")]
    public sealed class ArenaSettings : ScriptableObject
    {
        public float RoundSeconds = 120, Countdown = 4, TagRange = 1.65f, TagProtection = 2.5f;
        public float RescueSeconds = 1.5f, PotatoFuse = 18, DashCooldown = 6, DashImpulse = 12;
        public float PickupRespawn = 16, PickupDuration = 7, RespawnFloor = -12;
        public float BotRepathSeconds = .65f, BotJumpInterval = 1.2f, BotSprintSpeed = 8;
        public int DefaultBots = 6, MaxPlayers = 12, Port = 7777;
        public float SnapshotInterval = .05f, ClientTimeout = 8, InputTimeout = .35f;
        public float MapHalfSize = 38, SpawnClearance = 4;
        public BotDifficulty Difficulty=BotDifficulty.Standard;
        public bool Abilities=true, Pickups=true, Traversal=true, DoubleJump=true, Stamina=true, SlideBoost=true, TagCombos=true;
        public bool Practice=false, RotateMaps=false;
        public float SpeedMultiplier=1, GravityMultiplier=1, ScoreLimit=0;
        public float ShieldSeconds=3, BlinkDistance=7, LeapSpeed=12, PulseSeconds=7;
        public float GrappleRange=30, GrapplePull=24, GrappleSeconds=2.5f, GrappleCooldown=8;
        public float MaxStamina=100, SprintDrain=14, StaminaRegen=20, SkillCost=25, DoubleJumpCost=18;
        public float LaunchSpeed=16, SlowMultiplier=.55f, PortalCooldown=3, SlideBoostImpulse=2.5f;
        public float[] SkillCooldowns={6,12,8,10,10,8,14,16,10,5};
        public bool Momentum=true,AirDash=true,EnergyPads=true,SpeedLanes=true,RequireReady=true;
        public float AirDashImpulse=7,AirDashCost=20,CooldownMultiplier=1;
        public bool ContactCombat=false;
        public bool Perks=true;public int MapTheme=0;
        public bool Ziplines=true,GravityBubbles=true;public int MapSeed=2606,MapDensity=18,MapStyle=0,SeriesLength=3;
        public void Validate()
        {
            MapSeed=Mathf.Clamp(MapSeed,0,999999);MapDensity=Mathf.Clamp(MapDensity,6,25);MapStyle=Mathf.Clamp(MapStyle,0,3);SeriesLength=Mathf.Clamp(SeriesLength,1,7);
            RoundSeconds=Safe(RoundSeconds,30,900,120);MaxPlayers=Mathf.Clamp(MaxPlayers,2,12);DefaultBots=Mathf.Clamp(DefaultBots,1,MaxPlayers-1);
            TagRange=Safe(TagRange,.8f,3,1.65f);TagProtection=Safe(TagProtection,.5f,6,2.5f);RescueSeconds=Safe(RescueSeconds,.5f,5,1.5f);PotatoFuse=Safe(PotatoFuse,5,40,18);
            SpeedMultiplier=Safe(SpeedMultiplier,.5f,1.75f,1);GravityMultiplier=Safe(GravityMultiplier,.35f,1.75f,1);ScoreLimit=Safe(ScoreLimit,0,1000,0);
            MaxStamina=Safe(MaxStamina,20,200,100);SprintDrain=Safe(SprintDrain,0,50,14);StaminaRegen=Safe(StaminaRegen,0,100,20);SkillCost=Safe(SkillCost,0,100,25);DoubleJumpCost=Safe(DoubleJumpCost,0,100,18);
            CooldownMultiplier=Safe(CooldownMultiplier,.25f,3,1);AirDashImpulse=Safe(AirDashImpulse,1,20,7);AirDashCost=Safe(AirDashCost,0,100,20);Countdown=Safe(Countdown,0,10,4);Difficulty=(BotDifficulty)Mathf.Clamp((int)Difficulty,0,2);MapTheme=Mathf.Clamp(MapTheme,0,2);Port=Mathf.Clamp(Port,1024,65535);
            SnapshotInterval=Safe(SnapshotInterval,.033f,.2f,.05f);InputTimeout=Safe(InputTimeout,.15f,2,.35f);ClientTimeout=Safe(ClientTimeout,3,30,8);
            if(SkillCooldowns==null)SkillCooldowns=FinalCatalog.DefaultCooldowns();else if(SkillCooldowns.Length!=24){var migrated=FinalCatalog.DefaultCooldowns();System.Array.Copy(SkillCooldowns,migrated,System.Math.Min(SkillCooldowns.Length,migrated.Length));SkillCooldowns=migrated;}
            for(int i=0;i<SkillCooldowns.Length;i++)SkillCooldowns[i]=Safe(SkillCooldowns[i],1,60,8);
        }
        static float Safe(float value,float min,float max,float fallback)=>MatchRules.Finite(value)?Mathf.Clamp(value,min,max):fallback;
    }
}
