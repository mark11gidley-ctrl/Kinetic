using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
namespace ParkourTag.Arena
{
    public sealed class ArenaRunner : MonoBehaviour, IMovementInputSource
    {
        public Perk PerkChoice;public float CloakUntil,SlowUntil,MagnetUntil,AnchorUntil,JetUntil,RecoveryUntil;public Vector3 AnchorPosition;
        public int Id, LocalSlot=-1; public bool Bot; public float Yaw, Pitch, DashReady, ShieldUntil, SpeedUntil;
        public ParkourCharacter Character; public Camera View; public MovementInput Intent;
        public Vector3 NetworkTarget; public float NetworkYaw;
        public ArenaHumanoid Humanoid;public ArenaFootsteps Footsteps;public Transform Headwear;
        public bool ShoveBuffered,GuardHeld,Guarding,PoseGrounded,PoseCrouched;public int PoseState;public float AttackReady,AttackPoseUntil,StaggerUntil,GuardStarted,GuardReady;
        public Renderer Body; public Material BodyMaterial; public Transform Visor;
        public float LastInput; public bool JumpBuffered, DashBuffered;
        public Skill SkillChoice;public int SuitColor,Headgear,Collected,SkillUses;public bool WantsTrail=true,UsedAirJump;
        public bool InteractBuffered;public float ZipUntil,ZipReady;public Vector3 ZipTarget;
        public bool AirDashBuffered,AirDashUsed;public float Momentum;
        public float Energy=100,RevealUntil,GrappleUntil,TraversalReady,SlideReady;public Vector3 GrappleAnchor;
        public Transform Cosmetics;public Material AccentMaterial;public TrailRenderer Trail;public LineRenderer Rope;
        bool crouchBuffered;
        float repath, jumpTimer, stuck; Vector3 lastPosition; readonly NavMeshPath path=new NavMeshPath(); int corner;
        public MovementInput ConsumeTickInput()=>Intent;
        public void SampleDevices(ArenaPreferences preferences)
        {
            float sensitivity=preferences.Sensitivity;
            var k=Keyboard.current; var m=Mouse.current; var pad=LocalSlot==1?(Gamepad.all.Count>0?Gamepad.all[0]:null):null;
            Vector2 move=Vector2.zero; InputButtons held=0;
            if(LocalSlot==0&&k!=null)
            {
                move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
                if(k.leftShiftKey.isPressed) held|=InputButtons.Sprint;
                if(k.leftCtrlKey.isPressed||k.cKey.isPressed) held|=InputButtons.Crouch;
                if(k.leftCtrlKey.wasPressedThisFrame||k.cKey.wasPressedThisFrame)crouchBuffered=true;
                if(k.spaceKey.wasPressedThisFrame) JumpBuffered=true;
                if(k.spaceKey.isPressed)held|=InputButtons.Jump;
                if(k.fKey.wasPressedThisFrame)InteractBuffered=true;
                GuardHeld=k.gKey.isPressed;if(m!=null&&m.rightButton.wasPressedThisFrame)ShoveBuffered=true;
                if(k.qKey.wasPressedThisFrame)AirDashBuffered=true;
                if(k.eKey.wasPressedThisFrame) DashBuffered=true;
                if(m!=null) {var d=m.delta.ReadValue()*sensitivity; Yaw+=d.x; Pitch=Mathf.Clamp(Pitch+d.y*(preferences.InvertY?1:-1),-85,85); if(m.leftButton.wasPressedThisFrame) DashBuffered=true;}
            }
            if(pad!=null)
            {
                move=pad.leftStick.ReadValue(); var look=pad.rightStick.ReadValue()*Time.unscaledDeltaTime*preferences.GamepadSensitivity;
                Yaw+=look.x; Pitch=Mathf.Clamp(Pitch+look.y*(preferences.InvertY?1:-1),-85,85);
                if(pad.leftStickButton.isPressed) held|=InputButtons.Sprint;
                if(pad.buttonEast.isPressed) held|=InputButtons.Crouch;
                if(pad.buttonEast.wasPressedThisFrame)crouchBuffered=true;
                if(pad.buttonSouth.wasPressedThisFrame) JumpBuffered=true;
                if(pad.buttonSouth.isPressed)held|=InputButtons.Jump;
                if(pad.buttonWest.wasPressedThisFrame)InteractBuffered=true;
                GuardHeld=pad.leftTrigger.isPressed;if(pad.leftShoulder.wasPressedThisFrame)ShoveBuffered=true;
                if(pad.rightShoulder.wasPressedThisFrame)AirDashBuffered=true;
                if(pad.rightTrigger.wasPressedThisFrame) DashBuffered=true;
            }
            if(preferences.AutoSprint&&move.y>.1f)held|=InputButtons.Sprint;
            Yaw=Mathf.Repeat(Yaw,360); Intent=new MovementInput{Move=Vector2.ClampMagnitude(move,1),Yaw=Yaw,Pitch=Pitch,Held=held};
        }
        public void Think(ArenaGame game,float dt)
        {
            if(game.Rules.Players.Count<=Id) return;
            var me=game.Rules.Players[Id]; ArenaRunner target=null; float best=float.MaxValue;
            foreach(var other in game.Runners)
            {
                if(other==this) continue; var p=game.Rules.Players[other.Id];if(p.Eliminated||other.CloakUntil>Time.time&&RevealUntil<=Time.time)continue;
                bool eligible=me.Hunter?!p.Hunter&&!p.Eliminated&&!p.Frozen:p.Hunter&&!p.Eliminated;
                if(game.Mode==TagMode.TeamCrown)eligible=me.Team!=p.Team&&p.Hunter;
                if(game.Mode==TagMode.TeamFreeze||game.Mode==TagMode.Heist||game.Mode==TagMode.TeamZone)eligible=me.Team!=p.Team&&!p.Frozen;
                if(game.Mode==TagMode.Vampire||game.Mode==TagMode.Knockout)eligible=true;
                if(game.Mode==TagMode.TeamCircuit)eligible=false;
                if(game.Mode==TagMode.Crown)eligible=me.Hunter?!p.Hunter:p.Hunter;
                if(game.Mode==TagMode.TeamTag)eligible=me.Team!=p.Team;
                if(game.Mode==TagMode.Bounty||game.Mode==TagMode.Hill)eligible=true;
                if(game.Mode==TagMode.Juggernaut)eligible=me.Hunter!=p.Hunter;
                if(game.Mode==TagMode.Checkpoint||game.Mode==TagMode.ZoneSurvival)eligible=false;
                if(game.Mode==TagMode.Capture)eligible=me.Team!=p.Team;
                if(game.Mode==TagMode.OrbRush)eligible=true;
                if((!me.Hunter&&game.Mode==TagMode.Freeze||game.Mode==TagMode.TeamFreeze&&me.Team==p.Team)&&p.Frozen)eligible=true;
                if(!eligible) continue; float d=(other.transform.position-transform.position).sqrMagnitude;
                if(d<best){best=d;target=other;}
            }
            var goal=game.Map.Spawns[(Id+Mathf.FloorToInt(game.Rules.Elapsed/8))%game.Map.Spawns.Count];
            if(target!=null)
            {
                bool rescue=!me.Hunter&&game.Rules.Players[target.Id].Frozen;
                bool chase=(game.Mode==TagMode.Crown||game.Mode==TagMode.TeamCrown)?!me.Hunter:game.Mode==TagMode.TeamTag||game.Mode==TagMode.Bounty||game.Mode==TagMode.Hill||game.Mode==TagMode.Juggernaut||game.Mode==TagMode.TeamFreeze||game.Mode==TagMode.Heist||game.Mode==TagMode.Vampire||game.Mode==TagMode.Knockout||game.Mode==TagMode.TeamZone||me.Hunter;
                var intercept=target.transform.position;if(chase&&!rescue&&game.Settings.Difficulty==BotDifficulty.Expert&&target.Character.IsInitialized)intercept+=Vector3.ClampMagnitude(target.Character.Motor.State.Velocity*.3f,3);
                goal=chase||rescue?intercept:transform.position+(transform.position-target.transform.position).normalized*14;
                goal.x=Mathf.Clamp(goal.x,-35,35); goal.z=Mathf.Clamp(goal.z,-35,35);
            }
            if(game.Mode==TagMode.Hill)goal=game.HillPosition;
            if(game.Mode==TagMode.Checkpoint)goal=game.Course[me.Checkpoints%game.Course.Length];
            if(game.Mode==TagMode.Capture||game.Mode==TagMode.OrbRush||game.Mode==TagMode.ZoneSurvival||game.Mode==TagMode.Heist||game.Mode==TagMode.TeamZone)goal=game.AscensionBotGoal(this);
            if(game.Mode==TagMode.TeamCircuit)goal=game.TeamCircuitGoal(this);
            goal=game.DecoyGoal(this,goal);repath-=dt;
            if(repath<=0)
            {
                repath=game.Settings.BotRepathSeconds*(game.Settings.Difficulty==BotDifficulty.Expert?.6f:game.Settings.Difficulty==BotDifficulty.Relaxed?1.6f:1); corner=1;path.ClearCorners();
                if(NavMesh.SamplePosition(transform.position,out var start,4,NavMesh.AllAreas)&&NavMesh.SamplePosition(goal,out var end,8,NavMesh.AllAreas)) NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path);
            }
            var corners=path.corners; Vector3 next=goal;
            if(corners.Length>corner){next=corners[corner];if(Vector3.Distance(transform.position,next)<1.2f)corner++;}
            var delta=next-transform.position;delta.y=0;
            if(delta.sqrMagnitude>.3f) Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            stuck=(transform.position-lastPosition).sqrMagnitude<.002f?stuck+dt:0;lastPosition=transform.position;
            jumpTimer-=dt;bool jump=jumpTimer<=0&&(stuck>.25f||Physics.Raycast(transform.position+Vector3.up*.6f,delta.normalized,1.1f,game.EnvironmentMask,QueryTriggerInteraction.Ignore));
            if(jump) jumpTimer=game.Settings.BotJumpInterval;
            bool rescuing=target!=null&&!me.Hunter&&(game.Mode==TagMode.Freeze||game.Mode==TagMode.TeamFreeze)&&game.Rules.Players[target.Id].Frozen&&best<game.Settings.TagRange*game.Settings.TagRange*.8f&&!Physics.Linecast(transform.position+Vector3.up,target.transform.position+Vector3.up,game.EnvironmentMask);
            Intent=new MovementInput{Move=!rescuing&&delta.sqrMagnitude>.25f?Vector2.up:Vector2.zero,Yaw=Yaw,Held=InputButtons.Sprint,Pressed=jump?InputButtons.Jump:InputButtons.None};
            if(target!=null&&best<100&&DashReady<=Time.time&&Random.value<dt*(game.Settings.Difficulty==BotDifficulty.Expert?1.5f:.3f)) DashBuffered=true;
        }
        public MovementInput TickInput(bool allowed)
        {
            var i=Intent;if(JumpBuffered)i.Pressed|=InputButtons.Jump;if(crouchBuffered)i.Pressed|=InputButtons.Crouch;JumpBuffered=false;crouchBuffered=false;
            if(!allowed)i=new MovementInput{Yaw=Yaw,Pitch=Pitch};return i;
        }
        public void BufferButtons(int buttons){JumpBuffered|=((InputButtons)buttons&InputButtons.Jump)!=0;crouchBuffered|=((InputButtons)buttons&InputButtons.Crouch)!=0;}
        void OnDestroy(){if(BodyMaterial)Destroy(BodyMaterial);if(AccentMaterial)Destroy(AccentMaterial);if(Character&&Character.Settings)Destroy(Character.Settings);}
    }
}

