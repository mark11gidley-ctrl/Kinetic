using System;
using System.Linq;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        public ArenaPreferences Prefs=new ArenaPreferences();Career career=new Career();
        string matchId="",lastAward="";int roundNumber;float nextRecord;
        readonly string[] skillNames={"DASH","SHIELD","LEAP","BLINK","PULSE","GRAPPLE","OVERDRIVE","RECHARGE","STOMP","AIR BRAKE","RECALL","CLOAK","STASIS","RALLY","RECOVERY","HOOKSHOT","SIDESTEP","ROCKET BOOTS","SWAP","MAGNET","DECOY","TETHER","WARD","NOVA BURST"};
        readonly string[] skillDescriptions={"Burst forward to close a gap or escape.","Block tags for three seconds.","Launch upward. Useful for shortcuts and rooftop escapes.","Phase forward up to seven metres; stops before solid geometry.","Reveal every runner on your radar for seven seconds.","Aim at a wall or roof. Pull toward an anchor; activate again to release.","Gain five seconds of haste.","Recover energy immediately (net +30 with standard costs).","Knock nearby opponents away if line of sight is clear.","Brake your horizontal momentum and slow your fall.","First use places a ten-second anchor. Use again to return if the capsule is clear.","Hide your suit, nameplate and ordinary radar presence for five seconds. Pulse reveals you on radar.","Deploy a five-second slowing field that affects opponents.","Restore nearby allies energy and grant brief tag shields, with line of sight.","Refill stamina before the skill cost and resist slowing for three seconds.","Aim at a surface and launch toward it using collision-aware movement.","Short capsule-swept blink sideways; uses movement direction to choose a side.","Launch upward and hold Jump to sustain lift for three seconds, consuming energy.","Exchange clear positions with a nearby opponent. Both receive brief protection.","Attract nearby pickups and objective orbs with line of sight for seven seconds.","Place a seven-second hologram that can distract hunting bots.","Slow a nearby visible opponent for four seconds.","Deploy a five-second ward that protects you and nearby teammates from tags.","A combined upward dash, short shield and maximum FLOW burst."};
        readonly string[] hatNames={"NONE","HALO","ANTENNA","TWIN FINS","CROWN","HORNS","EARPODS","FIN VISOR","WINGS","COMMS","BANDANA","SPIRE"};
        static readonly Color[] Palette={new Color(.1f,.85f,1),new Color(1,.25f,.55f),new Color(.65f,.4f,1),new Color(1,.65f,.15f),new Color(.4f,1,.35f),new Color(1,.9f,.3f),new Color(.95f,.95f,1),new Color(.25f,.35f,.45f),new Color(1,.4f,.12f),new Color(.15f,1,.8f),new Color(.3f,.45f,1),new Color(.7f,.2f,.35f),new Color(.7f,1,.9f),new Color(.9f,.6f,1),new Color(.55f,.65f,.2f),new Color(1,.8f,.6f),new Color(.3f,.8f,.8f),new Color(.8f,.8f,.9f),new Color(.85f,.3f,.12f),new Color(.4f,.2f,.7f)};
        void LoadProfile()
        {
            try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("arena.profile.v3","{}"),Prefs);JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("arena.career.v3","{}"),career);}
            catch(ArgumentException){Prefs=new ArenaPreferences();career=new Career();}
            Prefs.Validate();ApplyPreferences();
        }
        void ApplyPreferences()
        {
            Prefs.Validate();sensitivity=Prefs.Sensitivity;fov=Prefs.Fov;volume=Prefs.Volume;
            Application.targetFrameRate=Prefs.Fps;QualitySettings.vSyncCount=0;
            QualitySettings.shadows=Prefs.Quality==0?ShadowQuality.Disable:ShadowQuality.All;QualitySettings.shadowDistance=Prefs.Quality==2?90:45;
            QualitySettings.antiAliasing=Prefs.Quality==2?4:0;
            if(Map)foreach(var light in Map.GetComponentsInChildren<Light>())light.shadows=Prefs.Quality==0?LightShadows.None:LightShadows.Soft;
            foreach(var a in Runners.Where(p=>p.LocalSlot>=0))
            {
                Decorate(a,(Prefs.Color+a.LocalSlot)%Palette.Length,Prefs.Headgear,Prefs.Trails,(Skill)Prefs.SkillChoice);
                a.name=a.LocalSlot==0?Prefs.Name:"Player 2";
                if(a.View)a.View.rect=localCount==1?new Rect(0,0,1,1):Prefs.VerticalSplit?new Rect(a.LocalSlot*.5f,0,.5f,1):new Rect(0,1-(a.LocalSlot+1)*.5f,1,.5f);
            }
        }
        void SaveProfile(){ApplyPreferences();PlayerPrefs.SetString("arena.profile.v3",JsonUtility.ToJson(Prefs));PlayerPrefs.Save();status="Preferences and loadout saved.";}
        void Decorate(ArenaRunner a,int color,int hat,bool trail,Skill skill,int perk=-1)
        {
            a.PerkChoice=Settings.Perks?(Perk)(perk<0?(a.LocalSlot>=0?Prefs.PerkChoice:a.Id%10):Mathf.Clamp(perk,0,9)):Perk.Balanced;a.SuitColor=Mathf.Clamp(color,0,19);a.Headgear=Mathf.Clamp(hat,0,11);a.SkillChoice=skill;a.WantsTrail=trail;
            if(a.Headwear){a.Headwear.gameObject.SetActive(false);Destroy(a.Headwear.gameObject);}
            if(a.Cosmetics){a.Cosmetics.gameObject.SetActive(false);Destroy(a.Cosmetics.gameObject);}if(a.AccentMaterial)Destroy(a.AccentMaterial);
            a.BodyMaterial.color=Palette[a.SuitColor];a.BodyMaterial.EnableKeyword("_EMISSION");a.BodyMaterial.SetColor("_EmissionColor",Palette[a.SuitColor]*.12f);
            a.Cosmetics=new GameObject("Loadout visuals").transform;a.Cosmetics.SetParent(a.transform,false);
            a.Headwear=new GameObject("Animated headwear").transform;a.Headwear.SetParent(a.Humanoid.Head,false);
            a.AccentMaterial=new Material(a.BodyMaterial);a.AccentMaterial.color=Color.white;
            void Shape(PrimitiveType type,Vector3 pos,Vector3 scale,Material material)
            {
                var o=GameObject.CreatePrimitive(type);var collider=o.GetComponent<Collider>();collider.enabled=false;Destroy(collider);o.transform.SetParent(a.Cosmetics,false);o.transform.localPosition=pos;if(pos.y>=1.7f&&pos.y<2.4f){o.transform.SetParent(a.Headwear,false);o.transform.localPosition=pos-new Vector3(0,1.85f,0);}o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;o.layer=a.LocalSlot>=0?30+a.LocalSlot:0;
            }
            Shape(PrimitiveType.Cube,new Vector3(0,1.3f,.18f),new Vector3(.28f,.08f,.025f),a.AccentMaterial);
            if(hat==1)Shape(PrimitiveType.Cylinder,new Vector3(0,2.04f,0),new Vector3(.5f,.04f,.5f),a.BodyMaterial);
            if(hat==2){Shape(PrimitiveType.Cylinder,new Vector3(0,2.08f,0),new Vector3(.04f,.18f,.04f),a.AccentMaterial);Shape(PrimitiveType.Sphere,new Vector3(0,2.29f,0),Vector3.one*.14f,a.BodyMaterial);}
            if(hat==3)foreach(int side in new[]{-1,1})Shape(PrimitiveType.Cube,new Vector3(side*.25f,1.95f,0),new Vector3(.1f,.4f,.2f),a.BodyMaterial);
            if(hat==4){Shape(PrimitiveType.Cylinder,new Vector3(0,1.96f,0),new Vector3(.45f,.07f,.45f),a.BodyMaterial);for(int i=-1;i<=1;i++)Shape(PrimitiveType.Cube,new Vector3(i*.16f,2.1f,.12f),new Vector3(.08f,.2f,.08f),a.AccentMaterial);}
            if(hat==5)foreach(int side in new[]{-1,1})Shape(PrimitiveType.Cube,new Vector3(side*.25f,2.1f,0),new Vector3(.12f,.4f,.12f),a.AccentMaterial);
            if(hat==6)foreach(int side in new[]{-1,1})Shape(PrimitiveType.Sphere,new Vector3(side*.35f,1.65f,0),new Vector3(.2f,.3f,.2f),a.BodyMaterial);
            if(hat==7)Shape(PrimitiveType.Cube,new Vector3(0,1.8f,.3f),new Vector3(.75f,.12f,.2f),a.BodyMaterial);
            if(hat==8)foreach(int side in new[]{-1,1})Shape(PrimitiveType.Cube,new Vector3(side*.5f,1.3f,-.1f),new Vector3(.5f,.12f,.4f),a.BodyMaterial);
            if(hat==9)Shape(PrimitiveType.Cube,new Vector3(.4f,1.7f,0),new Vector3(.15f,.5f,.2f),a.AccentMaterial);
            if(hat==10)Shape(PrimitiveType.Cube,new Vector3(0,1.5f,.34f),new Vector3(.6f,.3f,.12f),a.BodyMaterial);
            if(hat==11)Shape(PrimitiveType.Cylinder,new Vector3(0,2.12f,0),new Vector3(.12f,.3f,.12f),a.AccentMaterial);
            Shape(PrimitiveType.Sphere,new Vector3(0,2.6f,0),Vector3.one*.2f,a.AccentMaterial);
            var ribbon=new GameObject("Suit trail");ribbon.transform.SetParent(a.Cosmetics,false);ribbon.transform.localPosition=Vector3.up*.9f;ribbon.layer=a.LocalSlot>=0?30+a.LocalSlot:0;
            a.Trail=ribbon.AddComponent<TrailRenderer>();a.Trail.sharedMaterial=a.BodyMaterial;a.Trail.time=.3f;a.Trail.startWidth=.12f;a.Trail.endWidth=0;a.Trail.emitting=trail&&!Prefs.ReducedEffects;
            var rope=new GameObject("Grapple cable");rope.transform.SetParent(a.Cosmetics,false);a.Rope=rope.AddComponent<LineRenderer>();a.Rope.sharedMaterial=a.BodyMaterial;a.Rope.positionCount=2;a.Rope.startWidth=.04f;a.Rope.endWidth=.02f;a.Rope.enabled=false;
        }
        void ActivateSkill(ArenaRunner a)
        {
            a.ZipUntil=0;
            if(!Settings.Abilities||a.DashReady>Time.time||(Settings.Stamina&&a.Energy<Settings.SkillCost))return;
            ref var s=ref a.Character.Motor.State;Vector3 forward=Quaternion.Euler(0,a.Yaw,0)*Vector3.forward;
            if((int)a.SkillChoice>=10){if(!ActivateFinalSkill(a))return;CompleteSkill(a);return;}
            switch(a.SkillChoice)
            {
                case Skill.Dash:a.Character.Motor.Launch(s.Velocity+forward*Settings.DashImpulse,.15f,a.Intent);break;
                case Skill.Shield:a.ShieldUntil=Time.time+Settings.ShieldSeconds;break;
                case Skill.Leap:var launch=s.Velocity;launch.y=Mathf.Max(launch.y,Settings.LeapSpeed);a.Character.Motor.Launch(launch,.2f,a.Intent);break;
                case Skill.Blink:
                    float distance=Settings.BlinkDistance;
                    if(Physics.CapsuleCast(s.Position+Vector3.up*.4f,s.Position+Vector3.up*1.4f,.38f,forward,out var hit,distance,EnvironmentMask,QueryTriggerInteraction.Ignore))distance=Mathf.Max(0,hit.distance-.15f);
                    if(distance<.2f)return;
                    a.Character.Teleport(s.Position+forward*distance,a.Yaw);break;
                case Skill.Pulse:a.RevealUntil=Time.time+Settings.PulseSeconds;break;
                case Skill.Overdrive:a.SpeedUntil=Time.time+5;break;
                case Skill.Recharge:a.Energy=Mathf.Min(Settings.MaxStamina,a.Energy+55);break;
                case Skill.Stomp:Stomp(a);break;
                case Skill.AirBrake:var brake=s.Velocity;brake.x*=.15f;brake.z*=.15f;brake.y=Mathf.Max(-2,brake.y);a.Character.Motor.Launch(brake,.1f,a.Intent);break;
                case Skill.Grapple:
                    var aim=Quaternion.Euler(a.Pitch,a.Yaw,0)*Vector3.forward;
                    if(!Physics.Raycast(s.Position+Vector3.up*1.6f,aim,out var anchor,Settings.GrappleRange,EnvironmentMask,QueryTriggerInteraction.Ignore))return;
                    a.GrappleAnchor=anchor.point;a.GrappleUntil=Time.time+Settings.GrappleSeconds;break;
            }
            a.DashReady=Time.time+Settings.CooldownMultiplier*(a.PerkChoice==Perk.Engineer?.85f:1)*(Settings.SkillCooldowns!=null&&Settings.SkillCooldowns.Length>(int)a.SkillChoice?Settings.SkillCooldowns[(int)a.SkillChoice]:8);
            a.Energy=Mathf.Max(0,a.Energy-Settings.SkillCost);a.SkillUses++;Tone(880,.08f);
        }
        MovementInput Mechanics(ArenaRunner a,MovementInput input,float dt)
        {
            ref var s=ref a.Character.Motor.State;
            FinalMechanics(a,input,dt);
            if(Settings.Stamina)
            {
                bool sprint=(input.Held&InputButtons.Sprint)!=0&&input.Move.sqrMagnitude>.1f;
                a.Energy=Mathf.Clamp(a.Energy+(sprint?-Settings.SprintDrain*(a.PerkChoice==Perk.Sprinter?.8f:1):(a.Guarding?0:Settings.StaminaRegen)*(a.PerkChoice==Perk.Coolant?1.25f:1)*(a.JetUntil>Time.time&&(input.Held&InputButtons.Jump)!=0?0:1))*dt,0,Settings.MaxStamina);
                if(a.Energy<1)input.Held&=~InputButtons.Sprint;
            }
            else a.Energy=Settings.MaxStamina;
            if(s.Grounded){a.UsedAirJump=false;a.AirDashUsed=false;}
            Vector3 energyPosition=s.Position;
            if(Settings.EnergyPads&&Map.RechargePads.Any(p=>Vector3.Distance(energyPosition,p)<1.8f))a.Energy=Mathf.Min(Settings.MaxStamina,a.Energy+35*dt);
            if(a.AirDashBuffered&&Settings.AirDash&&!s.Grounded&&!a.AirDashUsed&&(!Settings.Stamina||a.Energy>=Settings.AirDashCost)){a.Character.Motor.Launch(s.Velocity+Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*Settings.AirDashImpulse,.15f,input);a.AirDashUsed=true;a.Energy=Mathf.Max(0,a.Energy-Settings.AirDashCost);}a.AirDashBuffered=false;
            a.Momentum=Mathf.Clamp(a.Momentum+(s.Velocity.magnitude>8?8:-16)*dt,0,100);
            if(Settings.DoubleJump&&!a.UsedAirJump&&!s.Grounded&&s.JumpedSinceGrounded&&s.AirTime>.15f&&(input.Pressed&InputButtons.Jump)!=0&&(!Settings.Stamina||a.Energy>=Settings.DoubleJumpCost*(a.PerkChoice==Perk.Acrobat?.75f:1)))
            {
                var launch=s.Velocity;launch.y=Mathf.Sqrt(2*a.Character.Settings.Air.Gravity*a.Character.Settings.Jump.Height)*.9f;a.Character.Motor.Launch(launch,.15f,input);a.UsedAirJump=true;a.Energy=Mathf.Max(0,a.Energy-Settings.DoubleJumpCost*(a.PerkChoice==Perk.Acrobat?.75f:1));input.Pressed&=~InputButtons.Jump;
            }
            if(Settings.SlideBoost&&s.Grounded&&(input.Pressed&InputButtons.Crouch)!=0&&s.Velocity.sqrMagnitude>25&&Time.time>=a.SlideReady)
            {s.Velocity+=Quaternion.Euler(0,a.Yaw,0)*Vector3.forward*Settings.SlideBoostImpulse;a.SlideReady=Time.time+2;}
            if(a.GrappleUntil>Time.time)
            {
                var direction=a.GrappleAnchor-(s.Position+Vector3.up);
                if(direction.magnitude<2)a.GrappleUntil=0;
                else{a.Character.Motor.Launch(s.Velocity+direction.normalized*Settings.GrapplePull*(a.PerkChoice==Perk.Slinger?1.2f:1)*dt,.1f,input);}
            }
            if(Settings.Traversal&&Time.time>=a.TraversalReady)
            {
                foreach(var pad in Map.LaunchPads)if(Vector3.Distance(s.Position,pad)<1.8f){var launch=s.Velocity;launch.y=Settings.LaunchSpeed;a.Character.Motor.Launch(launch,.3f,input);a.TraversalReady=Time.time+1;break;}
                for(int i=0;i<Map.Portals.Count;i++)if(Vector3.Distance(s.Position,Map.Portals[i])<1.6f)
                {var destination=Map.Portals[(i+1)%Map.Portals.Count]+Vector3.up*.3f;a.Character.Teleport(destination,a.Yaw);a.TraversalReady=Time.time+Settings.PortalCooldown;Rules.Players[a.Id].Protection=Mathf.Max(Rules.Players[a.Id].Protection,.5f);break;}
            }
            NewTraversal(a,ref input,dt);return input;
        }
        void FinishCareer()
        {
            if(Settings.Practice||dedicated||Rules.Players.Count==0)return;
            int id=client?clientId:0;if(id<0||id>=Rules.Players.Count)return;var p=Rules.Players[id];var a=Runners[id];
            if(career.Award(matchId,(int)p.Score,p.Tags,p.Rescues,Rules.IsWinner(id),(int)MapChoice,(int)Mode,a.Collected,a.SkillUses))
            {lastAward="+ XP earned | Level "+career.Level;PlayerPrefs.SetString("arena.career.v3",JsonUtility.ToJson(career));PlayerPrefs.Save();}
        }
        WirePacket Snapshot()=>new WirePacket
        {
            kind="state",sequence=++sequence,map=(int)MapChoice,mode=(int)Mode,running=running,finished=Rules.Finished,remaining=Rules.Remaining,fuse=Rules.Fuse,countdown=countdown,message=Rules.Event,outcome=Rules.Outcome,winningTeam=Rules.WinningTeam,match=matchId,options=JsonUtility.ToJson(Settings),
            elapsed=Rules.Elapsed,hillIndex=HillIndex,ascension=AscensionSnapshot(),fields=FinalFieldsSnapshot(),
            pickups=pickups.Select(p=>Mathf.Max(0,p.Ready-Time.time)).ToArray(),runners=Runners.Select(a=>
            {
                var s=a.Id<Rules.Players.Count?Rules.Players[a.Id]:null;
                return new WireRunner{id=a.Id,name=a.name,stance=a.Character.IsInitialized?(int)a.Character.Motor.State.StateId:0,grounded=a.Character.IsInitialized&&a.Character.Motor.State.Grounded,crouched=a.Character.IsInitialized&&a.Character.Motor.State.Crouched,guarding=a.Guarding,attack=Mathf.Max(0,a.AttackPoseUntil-Time.time),shoveCooldown=Mathf.Max(0,a.AttackReady-Time.time),position=a.transform.position,yaw=a.Yaw,score=s?.Score??0,tags=s?.Tags??0,rescues=s?.Rescues??0,team=s?.Team??a.Id%2,streak=s?.Streak??0,hunter=s?.Hunter??false,frozen=s?.Frozen??false,eliminated=s?.Eliminated??false,protection=s?.Protection??0,dash=Mathf.Max(0,a.DashReady-Time.time),shield=Mathf.Max(0,a.ShieldUntil-Time.time),speed=Mathf.Max(0,a.SpeedUntil-Time.time),color=a.SuitColor,hat=a.Headgear,perk=(int)a.PerkChoice,cloak=Mathf.Max(0,a.CloakUntil-Time.time),slow=Mathf.Max(0,a.SlowUntil-Time.time),magnet=Mathf.Max(0,a.MagnetUntil-Time.time),anchorTime=Mathf.Max(0,a.AnchorUntil-Time.time),jet=Mathf.Max(0,a.JetUntil-Time.time),skill=(int)a.SkillChoice,trail=a.WantsTrail,energy=a.Energy,reveal=Mathf.Max(0,a.RevealUntil-Time.time),grapple=Mathf.Max(0,a.GrappleUntil-Time.time),anchor=a.GrappleAnchor,collected=a.Collected,uses=a.SkillUses,momentum=a.Momentum,checkpoints=s?.Checkpoints??0,respawn=s?.Respawn??0,rescue=s?.RescueProgress??0,rescueRequired=s?.RescueRequired??0,zip=Mathf.Max(0,a.ZipUntil-Time.time),orbs=s?.Orbs??0,zonePressure=s?.ZonePressure??0,ready=ready.Contains(a.Id),bot=a.Bot};
            }).ToArray()
        };
        void StartNext(bool rotate)
        {
            if(client)return;
            ready.Clear();foreach(var r in Runners)if(r.LocalSlot>=0)ready.Add(r.Id);
            if(rotate){MapChoice=(ArenaMap)FinalCatalog.NextAuthored((int)MapChoice,1);BuildMap();}
            running=false;Rules.Finished=false;Rules.Players.Clear();paused=false;Lock(false);status="Next round ready. Guests: confirm ready again.";if(net==null)Begin();
        }
        void ApplyPreset(int preset)
        {
            Settings.ContactCombat=false;Settings.Perks=Settings.Ziplines=Settings.GravityBubbles=Settings.Momentum=Settings.AirDash=Settings.EnergyPads=Settings.SpeedLanes=Settings.Traversal=preset!=3;
            Settings.SpeedMultiplier=preset==1?1.35f:1;Settings.GravityMultiplier=preset==2?.45f:1;
            Settings.Abilities=preset!=3;Settings.Pickups=preset!=3;Settings.DoubleJump=preset!=3;Settings.SlideBoost=preset!=3;
            Settings.TagRange=preset==3?1.3f:1.65f;Settings.TagProtection=preset==1?1.2f:2.5f;Settings.Practice=preset==4;
            Settings.Validate();status=new[]{"Arcade preset applied","Turbo preset applied","Low gravity preset applied","Competitive preset applied","Practice: tags and career rewards disabled"}[preset];
        }
        void DrawRadar(Rect viewport,ArenaRunner local)
        {
            if(!Prefs.Minimap)return;var r=new Rect(viewport.xMax-152,viewport.yMax-180,132,132);GUI.Box(r,GUIContent.none,card);
            foreach(var a in Runners)
            {
                var s=Rules.Players[a.Id];bool reveal=local.RevealUntil>Time.time||a==local||s.Hunter||Rules.TeamMode&&s.Team==Rules.Players[local.Id].Team||Mode==TagMode.Hill||Mode==TagMode.Bounty||Mode==TagMode.Checkpoint||Mode==TagMode.OrbRush||Mode==TagMode.Capture;
                if(!reveal||s.Eliminated||a!=local&&a.CloakUntil>Time.time&&local.RevealUntil<=Time.time)continue;
                GUI.color=a==local?Color.white:s.Hunter?new Color(1,.4f,.2f):Color.cyan;
                GUI.DrawTexture(new Rect(r.center.x+a.transform.position.x*1.45f-3,r.center.y-a.transform.position.z*1.45f-3,6,6),Texture2D.whiteTexture);
            }
            GUI.color=Color.white;GUI.Label(new Rect(r.x,r.y-23,r.width,22),local.RevealUntil>Time.time?"PULSE REVEAL":"RADAR",small);
        }
        void RecordFrame()
        {
            if(!running||client||Time.time<nextRecord)return;nextRecord=Time.time+.25f;
            // Session timeline is bounded; this is a results tool, not a full simulation replay.
            if(timeline.Count>=480)timeline.RemoveAt(0);
            timeline.Add(Mathf.FloorToInt(Rules.Elapsed)+"s | "+Rules.Event);
        }
        readonly System.Collections.Generic.List<string> timeline=new System.Collections.Generic.List<string>();
        void FreezeCooldowns(float dt)
        {
            FreezeFinalCooldowns(dt);foreach(var a in Runners){if(a.AttackReady>Time.time-dt)a.AttackReady+=dt;if(a.GuardReady>Time.time-dt)a.GuardReady+=dt;if(a.AttackPoseUntil>Time.time-dt)a.AttackPoseUntil+=dt;if(a.StaggerUntil>Time.time-dt)a.StaggerUntil+=dt;if(a.Guarding)a.GuardStarted+=dt;if(a.ZipUntil>Time.time-dt)a.ZipUntil+=dt;if(a.ZipReady>Time.time-dt)a.ZipReady+=dt;if(a.DashReady>Time.time-dt)a.DashReady+=dt;if(a.ShieldUntil>Time.time-dt)a.ShieldUntil+=dt;if(a.SpeedUntil>Time.time-dt)a.SpeedUntil+=dt;if(a.RevealUntil>Time.time-dt)a.RevealUntil+=dt;if(a.GrappleUntil>Time.time-dt)a.GrappleUntil+=dt;if(a.TraversalReady>Time.time-dt)a.TraversalReady+=dt;if(a.SlideReady>Time.time-dt)a.SlideReady+=dt;}
            foreach(var p in pickups)if(p.Ready>Time.time-dt)p.Ready+=dt;
            for(int i=0;i<orbReady.Length;i++)if(orbReady[i]>Time.time-dt)orbReady[i]+=dt;
        }
    }
}

