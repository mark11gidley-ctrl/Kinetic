using ParkourTag.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        void ContactTick(float dt)
        {
            bool enabled=Settings.ContactCombat&&!trialActive;
            foreach(var a in Runners)
            {
                var s=Rules.Players[a.Id];bool allowed=enabled&&!s.Eliminated&&!s.Frozen;
                if(a.Bot&&allowed)
                {
                    a.GuardHeld=false;
                    foreach(var b in Runners)if(b!=a&&(b.transform.position-a.transform.position).sqrMagnitude<5){a.ShoveBuffered|=a.AttackReady<=Time.time;a.GuardHeld=b.AttackPoseUntil>Time.time;break;}
                }
                bool wasGuard=a.Guarding;
                a.Guarding=allowed&&a.GuardHeld&&(!Settings.Stamina||a.Energy>0)&&a.StaggerUntil<=Time.time;
                if(a.Guarding&&!wasGuard)
                {
                    if(Settings.Stamina&&a.Energy<ContactRules.GuardStartCost||a.GuardReady>Time.time)a.Guarding=false;
                    else {a.GuardStarted=Time.time;if(Settings.Stamina)a.Energy-=ContactRules.GuardStartCost;a.GuardReady=Time.time+.7f;}
                }
                if(a.Guarding&&Settings.Stamina)a.Energy=Mathf.Max(0,a.Energy-ContactRules.GuardDrain*dt);
            }
            // Resolve every defensive input before attacks, independent of runner slot order.
            foreach(var a in Runners)
            {
                var s=Rules.Players[a.Id];bool allowed=enabled&&!s.Eliminated&&!s.Frozen;
                bool attack=a.ShoveBuffered;a.ShoveBuffered=false;
                if(!attack||!allowed||a.Guarding||a.AttackReady>Time.time||a.StaggerUntil>Time.time||Settings.Stamina&&a.Energy<ContactRules.AttackCost)continue;
                a.AttackReady=Time.time+ContactRules.AttackCooldown;a.AttackPoseUntil=Time.time+.25f;if(Settings.Stamina)a.Energy-=ContactRules.AttackCost;a.CloakUntil=0;
                Vector3 forward=Quaternion.Euler(0,a.Yaw,0)*Vector3.forward;
                physicsLab?.Shove(a.transform.position+Vector3.up,forward);
                ArenaRunner target=null;float nearest=ContactRules.Range;
                foreach(var b in Runners)
                {
                    if(b==a||Rules.Players[b.Id].Eliminated||Rules.Players[b.Id].Frozen)continue;
                    if(Rules.TeamMode&&Rules.Players[b.Id].Team==s.Team)continue;
                    Vector3 delta=b.transform.position-a.transform.position;float distance=delta.magnitude;delta.y=0;
                    if(!ContactRules.InArc(distance,Vector3.Dot(forward,delta.normalized))||distance>nearest)continue;
                    if(Physics.Linecast(a.transform.position+Vector3.up,b.transform.position+Vector3.up,EnvironmentMask,QueryTriggerInteraction.Ignore))continue;
                    target=b;nearest=distance;
                }
                if(!target||target.ShieldUntil>Time.time)continue;
                Vector3 direction=target.transform.position-a.transform.position;direction.y=0;direction=direction.normalized;
                bool block=ContactRules.Blocks(target.Guarding,Vector3.Dot(Quaternion.Euler(0,target.Yaw,0)*Vector3.forward,-direction));
                if(ContactRules.Counter(block,Time.time-target.GuardStarted))
                {a.Character.Motor.State.Velocity-=direction*4;a.StaggerUntil=Time.time+.35f;Rules.Event=target.name+" countered a shove";Tone(980,.07f);continue;}
                target.Character.Motor.State.Velocity+=direction*ContactRules.Impulse(a.Character.Motor.State.HorizontalSpeed,block)+Vector3.up*(block?0:1.2f);
                target.StaggerUntil=Time.time+(block?.08f:.22f);target.CloakUntil=0;
                Rules.Event=block?target.name+" guarded":a.name+" shoved "+target.name;Tone(block?720:300,.06f);
            }
        }
        MovementInput ContactInput(ArenaRunner a,MovementInput input)
        {
            if(a.StaggerUntil>Time.time)return new MovementInput{Yaw=input.Yaw,Pitch=input.Pitch};
            if(a.Guarding){input.Move*=.45f;input.Held&=~InputButtons.Sprint;}
            return input;
        }
        void PhysicalHotkeys()
        {
            if(running&&!paused&&Keyboard.current?.vKey.wasPressedThisFrame==true){Prefs.ThirdPerson=!Prefs.ThirdPerson;PlayerPrefs.SetString("arena.profile.v3",JsonUtility.ToJson(Prefs));PlayerPrefs.Save();}
            if(physicsLab&&running&&!paused&&Keyboard.current?.rKey.wasPressedThisFrame==true)physicsLab.ResetProps();
        }
        void PresentCamera(ArenaRunner a,bool remote)
        {
            a.View.backgroundColor=RenderSettings.fogColor;
            bool effects=Prefs.CameraInertia&&!Prefs.ReducedEffects;
            var rotation=Quaternion.Euler(a.Pitch,a.Yaw,effects&&a.Humanoid?a.Humanoid.CameraRoll:0);
            float height=remote?(a.PoseCrouched?1.1f:1.65f):a.Character.IsInitialized?a.Character.Motor.EyeHeight:1.65f;
            Vector3 eye=a.transform.position+Vector3.up*height+(effects&&a.Humanoid?a.Humanoid.CameraOffset:Vector3.zero);
            a.View.cullingMask=Prefs.ThirdPerson?~0:~(1<<(30+a.LocalSlot));
            if(Prefs.ThirdPerson)
            {
                Vector3 pivot=eye,offset=rotation*new Vector3(.45f,.15f,-Prefs.CameraDistance);
                float distance=offset.magnitude;
                if(Physics.SphereCast(pivot,.18f,offset.normalized,out var hit,distance,EnvironmentMask,QueryTriggerInteraction.Ignore))distance=Mathf.Max(.1f,hit.distance-.08f);
                eye=pivot+offset.normalized*distance;
            }
            a.View.transform.SetPositionAndRotation(eye,rotation);
        }
    }
}
