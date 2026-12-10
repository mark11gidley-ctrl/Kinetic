using System;
using System.Collections.Generic;
using System.Linq;
using ParkourTag.Core;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        sealed class SkillField
        {
            public int Owner,Kind,VisualKind=-1;public Vector3 Position;public float Until;public GameObject Visual;
        }
        readonly List<SkillField> skillFields=new List<SkillField>();Material fieldMaterial;
        readonly string[] perkNames={"BALANCED","SPRINTER","ACROBAT","ENGINEER","RESCUER","SCAVENGER","TANK","AIRWALKER","SLINGER","COOLANT"};
        readonly string[] perkDescriptions={"Standard runner stats.","20% lower sprint energy drain.","25% lower double-jump energy cost.","15% shorter skill cooldowns.","25% faster freeze rescues.","30% longer haste/shield pickup duration.","An extra 0.5 seconds of tag immunity, with 5% lower movement speed.","8% less downward acceleration while airborne.","20% stronger grapple pull.","25% faster ordinary energy regeneration."};
        bool ClearCapsule(Vector3 p)=>Mathf.Abs(p.x)<38&&Mathf.Abs(p.z)<38&&p.y>-2&&p.y<35&&!Physics.CheckCapsule(p+Vector3.up*.4f,p+Vector3.up*1.4f,.36f,EnvironmentMask,QueryTriggerInteraction.Ignore);
        bool OtherTeam(ArenaRunner a,ArenaRunner b)=>!Rules.TeamMode||Rules.Players[a.Id].Team!=Rules.Players[b.Id].Team;
        ArenaRunner NearestOpponent(ArenaRunner a,float range)
        {
            return Runners.Where(b=>b!=a&&!Rules.Players[b.Id].Eliminated&&!Rules.Players[b.Id].Frozen&&OtherTeam(a,b)&&Vector3.Distance(a.transform.position,b.transform.position)<=range&&!Physics.Linecast(a.transform.position+Vector3.up,b.transform.position+Vector3.up,EnvironmentMask)).OrderBy(b=>(b.transform.position-a.transform.position).sqrMagnitude).FirstOrDefault();
        }
        bool ActivateFinalSkill(ArenaRunner a)
        {
            ref var state=ref a.Character.Motor.State;var forward=Quaternion.Euler(0,a.Yaw,0)*Vector3.forward;
            switch(a.SkillChoice)
            {
                case Skill.Recall:
                    if(a.AnchorUntil>Time.time){if(!ClearCapsule(a.AnchorPosition))return false;a.Character.Teleport(a.AnchorPosition,a.Yaw);a.AnchorUntil=0;Rules.Players[a.Id].Protection=Mathf.Max(.5f,Rules.Players[a.Id].Protection);}
                    else{a.AnchorPosition=state.Position;a.AnchorUntil=Time.time+10;}break;
                case Skill.Cloak:a.CloakUntil=Time.time+5;break;
                case Skill.Stasis:AddSkillField(a,0,5);break;
                case Skill.Rally:
                    foreach(var ally in Runners.Where(b=>b==a||Rules.TeamMode&&!OtherTeam(a,b)))
                        if(!Rules.Players[ally.Id].Eliminated&&Vector3.Distance(a.transform.position,ally.transform.position)<7&&!Physics.Linecast(a.transform.position+Vector3.up,ally.transform.position+Vector3.up,EnvironmentMask))
                        {ally.Energy=Mathf.Min(Settings.MaxStamina,ally.Energy+30);ally.ShieldUntil=Mathf.Max(ally.ShieldUntil,Time.time+1.5f);}break;
                case Skill.Recovery:a.Energy=Settings.MaxStamina;a.SlowUntil=0;a.RecoveryUntil=Time.time+3;break;
                case Skill.Hookshot:
                    var aim=Quaternion.Euler(a.Pitch,a.Yaw,0)*Vector3.forward;
                    if(!Physics.Raycast(state.Position+Vector3.up*1.5f,aim,out var hit,40,EnvironmentMask,QueryTriggerInteraction.Ignore))return false;
                    a.Character.Motor.Launch((hit.point-state.Position).normalized*18+Vector3.up*3,.2f,a.Intent);break;
                case Skill.Sidestep:
                    var side=Quaternion.Euler(0,a.Yaw,0)*Vector3.right*(a.Intent.Move.x<0?-1:1);float distance=4;
                    if(Physics.CapsuleCast(state.Position+Vector3.up*.4f,state.Position+Vector3.up*1.4f,.38f,side,out var wall,distance,EnvironmentMask,QueryTriggerInteraction.Ignore))distance=Mathf.Max(0,wall.distance-.15f);
                    if(distance<.2f)return false;a.Character.Teleport(state.Position+side*distance,a.Yaw);break;
                case Skill.RocketBoots:a.JetUntil=Time.time+3;a.Character.Motor.Launch(state.Velocity+Vector3.up*8,.2f,a.Intent);break;
                case Skill.Swap:
                    var other=NearestOpponent(a,12);if(other==null||!ClearCapsule(other.transform.position)||!ClearCapsule(a.transform.position))return false;
                    var origin=state.Position;a.Character.Teleport(other.transform.position,a.Yaw);other.Character.Teleport(origin,other.Yaw);
                    Rules.Players[a.Id].Protection=Mathf.Max(.6f,Rules.Players[a.Id].Protection);Rules.Players[other.Id].Protection=Mathf.Max(.6f,Rules.Players[other.Id].Protection);break;
                case Skill.Magnet:a.MagnetUntil=Time.time+7;break;
                case Skill.Decoy:AddSkillField(a,4,7);break;
                case Skill.Tether:var target=NearestOpponent(a,12);if(target==null)return false;target.SlowUntil=Time.time+4;break;
                case Skill.Ward:AddSkillField(a,5,5);break;
                case Skill.NovaBurst:a.Momentum=100;a.ShieldUntil=Time.time+.6f;a.Character.Motor.Launch(state.Velocity+forward*10+Vector3.up*5,.2f,a.Intent);break;
                default:return false;
            }
            return true;
        }
        void CompleteSkill(ArenaRunner a)
        {
            float cooldown=a.SkillChoice==Skill.Recall&&a.AnchorUntil>Time.time?1:Settings.SkillCooldowns[(int)a.SkillChoice];
            a.DashReady=Time.time+cooldown*Settings.CooldownMultiplier*(a.PerkChoice==Perk.Engineer?.85f:1);a.Energy=Mathf.Max(0,a.Energy-Settings.SkillCost);a.SkillUses++;Tone(880,.08f);
        }
        void AddSkillField(ArenaRunner a,int kind,float seconds)
        {
            if(skillFields.Count>=8){if(skillFields[0].Visual)Destroy(skillFields[0].Visual);skillFields.RemoveAt(0);}
            skillFields.Add(new SkillField{Owner=a.Id,Kind=kind,Position=a.transform.position,Until=Time.time+seconds});
        }
        float FinalSpeed(ArenaRunner a)
        {
            bool slow=a.SlowUntil>Time.time;
            foreach(var field in skillFields)if(field.Kind==0&&field.Until>Time.time&&field.Owner<Runners.Count&&OtherTeam(a,Runners[field.Owner])&&field.Owner!=a.Id&&(field.Position-a.transform.position).sqrMagnitude<25)slow=true;
            return (slow&&a.RecoveryUntil<=Time.time?.65f:1)*(a.PerkChoice==Perk.Tank?.95f:1);
        }
        void FinalMechanics(ArenaRunner a,MovementInput input,float dt)
        {
            ref var s=ref a.Character.Motor.State;
            if(Mode==TagMode.Overclock)a.Energy=Mathf.Min(Settings.MaxStamina,a.Energy+10*dt);
            if(!s.Grounded&&a.PerkChoice==Perk.Airwalker)s.Velocity.y+=a.Character.Settings.Air.Gravity*.08f*dt;
            if(a.JetUntil>Time.time&&(input.Held&InputButtons.Jump)!=0&&(!Settings.Stamina||a.Energy>dt*10))
            {s.Velocity.y=Mathf.Min(12,s.Velocity.y+a.Character.Settings.Air.Gravity*1.5f*dt);if(Settings.Stamina)a.Energy=Mathf.Max(0,a.Energy-dt*10);}
            foreach(var field in skillFields)if(field.Kind==5&&field.Until>Time.time&&(field.Owner==a.Id||Rules.TeamMode&&field.Owner<Runners.Count&&!OtherTeam(a,Runners[field.Owner]))&&(field.Position-a.transform.position).sqrMagnitude<25)a.ShieldUntil=Mathf.Max(a.ShieldUntil,Time.time+.08f);
        }
        public Vector3 DecoyGoal(ArenaRunner hunter,Vector3 fallback)
        {
            if(!Rules.Players[hunter.Id].Hunter&&Mode!=TagMode.TeamTag&&Mode!=TagMode.Knockout)return fallback;
            foreach(var f in skillFields)if(f.Kind==4&&f.Until>Time.time&&f.Owner!=hunter.Id&&f.Owner<Runners.Count&&OtherTeam(hunter,Runners[f.Owner])&&(f.Position-hunter.transform.position).sqrMagnitude<(fallback-hunter.transform.position).sqrMagnitude)
            {if((f.Position-hunter.transform.position).sqrMagnitude<2)f.Until=0;else return f.Position;}return fallback;
        }
        void FinalOnTag(ArenaRunner a,ArenaRunner b)
        {
            a.CloakUntil=b.CloakUntil=0;if(b.PerkChoice==Perk.Tank)Rules.Players[b.Id].Protection=Mathf.Max(Rules.Players[b.Id].Protection,Settings.TagProtection+.5f);
            if(Mode==TagMode.Vampire){a.Energy=Mathf.Min(Settings.MaxStamina,a.Energy+15);b.Energy=Mathf.Max(0,b.Energy-15);}
        }
        void ClearFinalFields(){foreach(var field in skillFields)if(field.Visual)Destroy(field.Visual);skillFields.Clear();}
        void FinalUpdate()
        {
            if(!running){ClearFinalFields();return;}
            for(int i=skillFields.Count-1;i>=0;i--)if(skillFields[i].Until<=Time.time){if(skillFields[i].Visual)Destroy(skillFields[i].Visual);skillFields.RemoveAt(i);}
            if(skillFields.Count>0&&!fieldMaterial){fieldMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));fieldMaterial.color=new Color(.6f,.3f,1);}
            foreach(var field in skillFields)
            {
                if(!field.Visual||field.VisualKind!=field.Kind)
                {
                    if(field.Visual)Destroy(field.Visual);field.Visual=GameObject.CreatePrimitive(field.Kind==4?PrimitiveType.Capsule:PrimitiveType.Cylinder);field.Visual.name="Skill effect "+field.Kind;field.Visual.GetComponent<Collider>().enabled=false;Destroy(field.Visual.GetComponent<Collider>());var renderer=field.Visual.GetComponent<Renderer>();renderer.sharedMaterial=fieldMaterial;var tint=new MaterialPropertyBlock();var color=field.Kind==5?Color.cyan:field.Kind==0?new Color(.7f,.2f,1):field.Owner<Runners.Count?Palette[Runners[field.Owner].SuitColor]:Color.magenta;tint.SetColor("_BaseColor",color);tint.SetColor("_Color",color);renderer.SetPropertyBlock(tint);field.VisualKind=field.Kind;
                }
                field.Visual.transform.position=field.Position+Vector3.up*(field.Kind==4?.9f:.04f);field.Visual.transform.localScale=field.Kind==4?new Vector3(.7f,.9f,.7f):new Vector3(10,.03f,10);
            }
        }
        FieldWire[] FinalFieldsSnapshot()=>skillFields.Select(f=>new FieldWire{owner=f.Owner,kind=f.Kind,position=f.Position,remaining=Mathf.Max(0,f.Until-Time.time)}).ToArray();
        void ApplyFinalFields(FieldWire[] fields)
        {
            if(fields==null)return;int count=Mathf.Min(8,fields.Length);
            while(skillFields.Count>count){if(skillFields[skillFields.Count-1].Visual)Destroy(skillFields[skillFields.Count-1].Visual);skillFields.RemoveAt(skillFields.Count-1);}
            for(int i=0;i<count;i++){if(skillFields.Count<=i)skillFields.Add(new SkillField());var field=skillFields[i];if(fields[i]==null||!MatchRules.Finite(fields[i].remaining)||!MatchRules.Finite(fields[i].position.x)||!MatchRules.Finite(fields[i].position.y)||!MatchRules.Finite(fields[i].position.z)||(fields[i].kind!=0&&fields[i].kind!=4&&fields[i].kind!=5)){field.Until=0;continue;}field.Owner=Mathf.Clamp(fields[i].owner,0,11);field.Kind=fields[i].kind;field.Position=fields[i].position;field.Until=Time.time+Mathf.Clamp(fields[i].remaining,0,10);}
        }
        void FreezeFinalCooldowns(float dt)
        {
            foreach(var f in skillFields)if(f.Until>Time.time-dt)f.Until+=dt;
            foreach(var a in Runners){if(a.CloakUntil>Time.time-dt)a.CloakUntil+=dt;if(a.AnchorUntil>Time.time-dt)a.AnchorUntil+=dt;if(a.JetUntil>Time.time-dt)a.JetUntil+=dt;if(a.SlowUntil>Time.time-dt)a.SlowUntil+=dt;if(a.MagnetUntil>Time.time-dt)a.MagnetUntil+=dt;if(a.RecoveryUntil>Time.time-dt)a.RecoveryUntil+=dt;}
        }
        [Serializable] sealed class LoadoutRecord{public int Skill,Perk,Color,Hat;public bool Trails=true;}
        void FinalLoadoutMenu()
        {
            Heading("PASSIVE PERK");if(Button(perkNames[Prefs.PerkChoice]))Prefs.PerkChoice=(Prefs.PerkChoice+1)%perkNames.Length;GUILayout.Label(perkDescriptions[Prefs.PerkChoice],label);
            Heading("SAVED LOADOUTS");GUILayout.BeginHorizontal();for(int i=0;i<5;i++)
            {
                if(Button("SAVE "+(i+1))){Prefs.Validate();PlayerPrefs.SetString("arena.loadout.final."+i,JsonUtility.ToJson(new LoadoutRecord{Skill=Prefs.SkillChoice,Perk=Prefs.PerkChoice,Color=Prefs.Color,Hat=Prefs.Headgear,Trails=Prefs.Trails}));PlayerPrefs.Save();status="Loadout saved.";}
                if(Button("LOAD "+(i+1))){if(!PlayerPrefs.HasKey("arena.loadout.final."+i)){status="Empty slot.";continue;}try{var item=JsonUtility.FromJson<LoadoutRecord>(PlayerPrefs.GetString("arena.loadout.final."+i));Prefs.SkillChoice=item.Skill;Prefs.PerkChoice=item.Perk;Prefs.Color=item.Color;Prefs.Headgear=item.Hat;Prefs.Trails=item.Trails;Prefs.Validate();}catch(ArgumentException){status="Loadout unreadable.";}}
            }GUILayout.EndHorizontal();
        }
    }
}
