using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using ParkourTag.Core;
using ParkourTag.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame : MonoBehaviour
    {
        public ArenaSettings Settings; public MovementSettings Movement; public SimulationSettings Simulation;
        public ArenaMaps Map; public ArenaMap MapChoice; public TagMode Mode;
        public readonly MatchRules Rules=new MatchRules(); public readonly List<ArenaRunner> Runners=new List<ArenaRunner>();
        public int EnvironmentMask=>~(1<<LayerMask.NameToLayer("Player"));
        int botCount=6,localCount=1,clientId=-1,sequence,lastSnapshot=-1;
        float countdown,sendAt,helloAt,lastServer; bool running,paused,client,recorded; string status="",address="192.168.1.10";
        float sensitivity=.12f,fov=92,volume=.35f; bool sound=true; LanTransport net;
        readonly List<Pickup> pickups=new List<Pickup>(); AudioSource audioSource;
        sealed class Pickup {public GameObject Object;public Material Material;public int Type;public float Ready;public Vector3 Origin;}
        void Start()
        {
            Settings=Instantiate(Settings);if(PlayerPrefs.HasKey("arena.match.v3"))try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("arena.match.v3"),Settings);}catch(ArgumentException){}Settings.Validate();
            botCount=Settings.DefaultBots;LoadProfile();
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;
            BuildMap(); Lobby();ParseDedicated();
        }
        void BuildMap()
        {
            ClosePhysicsPlayground();ClearFinalFields();if(Map){Map.gameObject.SetActive(false);Destroy(Map.gameObject);} foreach(var p in pickups){if(p.Object)Destroy(p.Object);if(p.Material)Destroy(p.Material);}pickups.Clear();
            Map=new GameObject("Arena â€¢ "+MapChoice).AddComponent<ArenaMaps>();Map.Recipe=new MapRecipe{Seed=Settings.MapSeed,Count=Settings.MapDensity,Style=Settings.MapStyle};Map.Build(MapChoice);Map.SetTheme(Settings.MapTheme);BuildObjectiveVisuals();
            foreach(var light in Map.GetComponentsInChildren<Light>())light.shadows=Prefs.Quality==0?LightShadows.None:LightShadows.Soft;
            for(int i=0;i<Map.Pickups.Count;i++)
            {
                var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=i%2==0?"SPEED pickup":"SHIELD pickup";Destroy(o.GetComponent<Collider>());o.transform.localScale=Vector3.one*.65f;o.transform.position=Map.Pickups[i];o.transform.SetParent(Map.transform);
                var material=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));material.color=i%2==0?Color.yellow:Color.cyan;material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",material.color*2);o.GetComponent<Renderer>().sharedMaterial=material;
                pickups.Add(new Pickup{Object=o,Material=material,Type=i%2,Origin=Map.Pickups[i]});
            }
        }
        void ClearRunners(){foreach(var p in Runners)if(p){p.gameObject.SetActive(false);Destroy(p.gameObject);}Runners.Clear();}
        void Lobby()
        {
            ClosePhysicsPlayground();ClosePhysicsPlayground();EndTrial();running=false;paused=false;recorded=false;Rules.Players.Clear();Rules.Finished=false;Rules.Remaining=0;Rules.Event="Lobby ready";ClearRunners();
            for(int i=0;i<localCount+botCount;i++) Spawn(i,i<localCount?i:-1,i>=localCount,i<localCount?(i==0?Prefs.Name:"Player 2"):"BOT "+(i-localCount+1));
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        ArenaRunner Spawn(int id,int local,bool bot,string label)
        {
            var root=new GameObject(label);root.SetActive(false);root.layer=LayerMask.NameToLayer("Player");
            root.transform.position=Map.Spawns[id%Map.Spawns.Count];
            var a=root.AddComponent<ArenaRunner>();a.Id=id;a.Bot=bot;a.LocalSlot=local;a.NetworkTarget=root.transform.position;
            root.AddComponent<CapsuleCollider>();a.Character=root.AddComponent<ParkourCharacter>();
            var settings=Instantiate(Movement);a.Character.Configure(settings,Simulation,a);a.Character.SimulateLocally=false;
            // Per-runner settings allow pickup modifiers without modifying the project's source asset.
            a.Character.Settings.Ground.SprintSpeed=bot?Settings.BotSprintSpeed:Movement.Ground.SprintSpeed;
            a.BodyMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));a.BodyMaterial.color=Color.cyan;
            a.Humanoid=root.AddComponent<ArenaHumanoid>();a.Humanoid.Build(a);a.Footsteps=root.AddComponent<ArenaFootsteps>();
            if(local>=0)
            {
                var camera=new GameObject("Player "+(local+1)+" camera");camera.transform.SetParent(root.transform,false);a.View=camera.AddComponent<Camera>();a.View.nearClipPlane=.06f;a.View.farClipPlane=180;a.View.fieldOfView=fov;a.View.cullingMask=~(1<<(30+local));a.View.clearFlags=CameraClearFlags.SolidColor;a.View.backgroundColor=new Color(.035f,.055f,.1f);
                if(local==0)camera.AddComponent<AudioListener>();a.View.rect=localCount==1?new Rect(0,0,1,1):Prefs.VerticalSplit?new Rect(local*.5f,0,.5f,1):new Rect(0,1-(local+1)*.5f,1,.5f);
            }
            Decorate(a,local>=0?(Prefs.Color+local)%Palette.Length:id%Palette.Length,local>=0?Prefs.Headgear:id%12,local>=0?Prefs.Trails:true,local>=0?(Skill)Prefs.SkillChoice:(Skill)(id%24));
            root.SetActive(true);Runners.Add(a);return a;
        }
        void Begin()
        {
            if(client)return;
            ClosePhysicsPlayground();if(!CanStartMatch()){status="Waiting for every connected guest to ready up.";return;}
            if(new[]{TagMode.TeamTag,TagMode.Capture,TagMode.TeamFreeze,TagMode.TeamCrown,TagMode.Heist,TagMode.TeamCircuit,TagMode.TeamZone}.Contains(Mode)&&Runners.Count%2==1&&Runners.Count<Settings.MaxPlayers){int balanceId=Runners.Count;Spawn(balanceId,-1,true,"BALANCE BOT");botCount++;}
            Settings.Validate();Rules.Combos=Settings.TagCombos;Rules.Begin(Runners.Select(p=>p.name),Mode,Settings.RoundSeconds,Settings.TagProtection,Settings.PotatoFuse,Settings.ScoreLimit,roundNumber++%Runners.Count);
            lastAward=Settings.Practice?"Practice / no rewards":"";PrepareAscensionRound();matchId=Guid.NewGuid().ToString("N");timeline.Clear();nextRecord=0;
            foreach(var p in Runners)
            {
                p.Character.Settings.Air.Gravity=Movement.Air.Gravity*Settings.GravityMultiplier;
                // Recreate the motor so its cached jump velocity uses the new gravity.
                p.Character.Configure(p.Character.Settings,Simulation,p);p.Character.SimulateLocally=false;
                p.Character.Teleport((Mode==TagMode.Checkpoint||Mode==TagMode.TeamCircuit)?new Vector3(-35+(p.Id%4)*2,.15f,-34+(p.Id/4)*2):Map.Spawns[p.Id%Map.Spawns.Count],0);p.DashReady=0;p.ShieldUntil=0;p.SpeedUntil=0;p.Energy=Settings.MaxStamina;p.RevealUntil=p.GrappleUntil=0;p.Collected=p.SkillUses=0;p.CloakUntil=p.SlowUntil=p.MagnetUntil=p.AnchorUntil=p.JetUntil=p.RecoveryUntil=0;p.PerkChoice=!Settings.Perks?Perk.Balanced:p.LocalSlot>=0?(Perk)Prefs.PerkChoice:p.Bot?(Perk)(p.Id%10):p.PerkChoice;
                p.AttackReady=p.AttackPoseUntil=p.StaggerUntil=p.GuardStarted=p.GuardReady=0;p.Guarding=p.GuardHeld=p.ShoveBuffered=false;p.ZipUntil=p.ZipReady=0;p.InteractBuffered=false;p.UsedAirJump=false;p.AirDashUsed=false;p.AirDashBuffered=false;p.Momentum=0;
            }
            foreach(var pickup in pickups)pickup.Ready=0;
            running=true;paused=false;recorded=false;countdown=Settings.Countdown;Lock(true);Tone(650,.15f);
        }
        void Lock(bool value){Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
        void Update()
        {
            PhysicalHotkeys();if(physicsLab)physicsLab.Suspend(paused||Rules.Finished);net?.Poll();SessionUpdate();UpdateObjectives();FinalUpdate();
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true&&running){paused=!paused;Lock(!paused);}
            if(running&&paused&&net==null&&!Rules.Finished)FreezeCooldowns(Time.deltaTime);
            if(running&&!Rules.Finished&&!paused&&countdown<=0)
                foreach(var p in Runners.Where(p=>p.LocalSlot>=0))p.SampleDevices(Prefs);
            else foreach(var p in Runners.Where(p=>p.LocalSlot>=0)){p.Intent=new MovementInput{Yaw=p.Yaw,Pitch=p.Pitch};p.JumpBuffered=p.DashBuffered=p.AirDashBuffered=p.InteractBuffered=p.ShoveBuffered=p.GuardHeld=false;}
            if(net!=null&&client)
            {
                if(clientId<0&&Time.unscaledTime>=helloAt){net.Send(new WirePacket{kind="hello",token=resumeToken,room=roomCode,name=Prefs.Name,color=Prefs.Color,hat=Prefs.Headgear,skill=Prefs.SkillChoice,perk=Prefs.PerkChoice,trail=Prefs.Trails});helloAt=Time.unscaledTime+1;}
                if(clientId>=0&&Time.unscaledTime>=sendAt)
                {
                    sendAt=Time.unscaledTime+Settings.SnapshotInterval;var p=Runners.FirstOrDefault(x=>x.Id==clientId);var i=p!=null?p.TickInput(running&&!paused&&!Rules.Finished):default;
                    net.Send(new WirePacket{kind="input",sequence=++sequence,move=i.Move,yaw=i.Yaw,pitch=i.Pitch,held=(int)i.Held,pressed=(int)i.Pressed,interact=p!=null&&p.InteractBuffered,airDash=p!=null&&p.AirDashBuffered,dash=p!=null&&p.DashBuffered,shove=p!=null&&p.ShoveBuffered,guard=p!=null&&p.GuardHeld});if(p!=null){p.DashBuffered=false;p.AirDashBuffered=false;p.InteractBuffered=false;p.ShoveBuffered=false;}
                }
                if(Time.unscaledTime-lastServer>Settings.ClientTimeout){bool connected=clientId>=0;Disconnect();status=connected?"Host disconnected. Returned to solo lobby.":"No response. Check the host address, lobby and private-network firewall access.";}
            }
            foreach(var pickup in pickups)
            {
                pickup.Object.SetActive(Settings.Pickups&&Time.time>=pickup.Ready);pickup.Object.transform.position=pickup.Origin+Vector3.up*(Prefs.ReducedEffects?0:Mathf.Sin(Time.time*2)*.15f);if(!Prefs.ReducedEffects)pickup.Object.transform.Rotate(30*Time.deltaTime,55*Time.deltaTime,0);
            }
            if(running&&Rules.Finished&&!recorded){recorded=true;Lock(false);if(!trialActive){RecordSeries();FinishCareer();}dedicatedNext=Time.unscaledTime+10;Tone(880,.3f);}
            if(trialActive&&running&&!paused&&!Rules.Finished&&Keyboard.current?.rKey.wasPressedThisFrame==true)RestartTrial();RecordFrame();
        }
        void FixedUpdate()
        {
            if(client)
            {
                foreach(var p in Runners){p.transform.position=Vector3.Lerp(p.transform.position,p.NetworkTarget,1-Mathf.Exp(-18*Time.fixedDeltaTime));p.transform.rotation=Quaternion.Euler(0,p.NetworkYaw,0);}return;
            }
            if(running&&!Rules.Finished&&(!paused||net!=null))
            {
                float dt=Time.fixedDeltaTime;countdown=Mathf.Max(0,countdown-dt);
                if(countdown<=0)
                {
                    if(trialActive)trial.Tick(dt);else Rules.Tick(dt);
                    ContactTick(dt);
                    foreach(var a in Runners)
                    {
                        var s=Rules.Players[a.Id];if(a.Bot&&!physicsLab)a.Think(this,dt);else if(a.Bot&&physicsLab)a.Intent=new MovementInput{Yaw=a.Yaw};
                        if(a.LocalSlot<0&&!a.Bot&&Time.unscaledTime-a.LastInput>Settings.InputTimeout){a.Intent=default;a.GuardHeld=a.ShoveBuffered=false;}
                        if(a.LocalSlot<0&&!a.Bot&&Time.unscaledTime-a.LastInput>Settings.ClientTimeout){a.Bot=true;Rules.Event=a.name+" disconnected; bot takeover";}
                        if(s.Eliminated&&Rules.RespawnPlayer(a.Id)){a.Character.Teleport(Map.Spawns[a.Id%Map.Spawns.Count],0);a.Energy=Settings.MaxStamina;}
                        if(s.Frozen||s.Eliminated){a.ZipUntil=0;a.DashBuffered=a.AirDashBuffered=a.InteractBuffered=false;continue;}
                        if(trialActive&&a.transform.position.y<Settings.RespawnFloor)RecoverTrial();
                        if(a.transform.position.y<(physicsLab?20:Settings.RespawnFloor)){DropFlag(a);a.Character.Teleport(physicsLab?physicsLab.Spawn(a.Id):Map.Spawns[a.Id%Map.Spawns.Count],0);s.Protection=Settings.TagProtection;}
                        float slow=Settings.Traversal&&Map.SlowZones.Any(p=>Vector3.Distance(a.transform.position,p)<2.5f)?Settings.SlowMultiplier:1;
                        float difficulty=a.Bot?(Settings.Difficulty==BotDifficulty.Relaxed?.8f:Settings.Difficulty==BotDifficulty.Expert?1.08f:1):1;
                        float lane=Settings.SpeedLanes&&a.Character.Motor.State.Grounded&&Map.BoostLanes.Any(p=>Mathf.Abs(a.transform.position.x-p.x)<1.6f&&Mathf.Abs(a.transform.position.z-p.z)<6)?1.25f:1;
                        float speed=FinalSpeed(a)*(Mode==TagMode.Overclock?1.2f:1)*Settings.SpeedMultiplier*(a.SpeedUntil>Time.time?1.35f:1)*slow*lane*(Settings.Momentum?1+a.Momentum*.0015f:1);
                        a.Character.Settings.Ground.SprintSpeed=(a.Bot?Settings.BotSprintSpeed*difficulty:Movement.Ground.SprintSpeed)*speed;
                        a.Character.Settings.Ground.WalkSpeed=Movement.Ground.WalkSpeed*speed;
                        a.Character.Settings.Ground.Friction=Movement.Ground.Friction*(MapChoice==ArenaMap.Iceworks?.35f:1);
                        if(a.DashBuffered){if(a.GrappleUntil>Time.time)a.GrappleUntil=0;else ActivateSkill(a);}
                        a.DashBuffered=false;var input=Mechanics(a,a.TickInput(true),dt);a.Character.SimulateTick(ContactInput(a,input),dt);a.transform.SetPositionAndRotation(a.Character.Motor.State.Position,Quaternion.Euler(0,a.Character.Motor.State.Yaw,0));
                        physicsLab?.Push(a);
                        foreach(var p in pickups)if(Settings.Pickups&&Time.time>=p.Ready&&(a.transform.position+Vector3.up-p.Origin).sqrMagnitude<(a.MagnetUntil>Time.time?36:2.5f)&&!Physics.Linecast(a.transform.position+Vector3.up,p.Origin,EnvironmentMask)){p.Ready=Time.time+Settings.PickupRespawn;a.Collected++;if(p.Type==0)a.SpeedUntil=Time.time+Settings.PickupDuration*(a.PerkChoice==Perk.Scavenger?1.3f:1);else a.ShieldUntil=Time.time+Settings.PickupDuration*(a.PerkChoice==Perk.Scavenger?1.3f:1);Tone(p.Type==0?1100:750,.08f);}
                    }
                    if(trialActive)TickTrial();else if(!Settings.Practice)TickObjectives(dt);
                    for(int i=0;i<Runners.Count;i++)
                    {
                        var a=Runners[i];
                        for(int j=0;j<Runners.Count;j++)
                        {
                            if(i==j)continue;var b=Runners[j];
                            if(Vector3.Distance(a.transform.position,b.transform.position)>Settings.TagRange)continue;
                            if(Physics.Linecast(a.transform.position+Vector3.up,b.transform.position+Vector3.up,EnvironmentMask,QueryTriggerInteraction.Ignore))continue;
                            if(!trialActive&&!Settings.Practice&&i<j)
                            {
                                bool ab=Rules.CanTag(i,j)&&b.ShieldUntil<=Time.time,ba=Rules.CanTag(j,i)&&a.ShieldUntil<=Time.time;
                                if(ab&&ba){if(UnityEngine.Random.value<.5f)ba=false;else ab=false;}
                                if(ab&&Rules.Tag(i,j)){OnTag(a,b);Tone(440,.12f);}else if(ba&&Rules.Tag(j,i)){OnTag(b,a);Tone(440,.12f);}
                            }
                        }
                        if(Rules.Players[i].Frozen)
                        {
                            var helper=Runners.FirstOrDefault(p=>p!=a&&!Rules.Players[p.Id].Hunter&&!Rules.Players[p.Id].Frozen&&!Rules.Players[p.Id].Eliminated&&(Mode!=TagMode.TeamFreeze||Rules.Players[p.Id].Team==Rules.Players[i].Team)&&Vector3.Distance(a.transform.position,p.transform.position)<=Settings.TagRange&&!Physics.Linecast(a.transform.position+Vector3.up,p.transform.position+Vector3.up,EnvironmentMask,QueryTriggerInteraction.Ignore));
                            if(helper!=null)Rules.Rescue(helper.Id,i,dt,Settings.RescueSeconds*(helper.PerkChoice==Perk.Rescuer?.75f:1));else Rules.Players[i].RescueProgress=0;
                        }
                    }
                }
            }
            if(net!=null&&Time.unscaledTime>=sendAt)
            {
                sendAt=Time.unscaledTime+Settings.SnapshotInterval;
                net.Send(Snapshot());
            }
        }
        void LateUpdate()
        {
            foreach(var a in Runners)
            {
                var s=a.Id<Rules.Players.Count?Rules.Players[a.Id]:null;
                var color=s?.Eliminated==true?Color.gray:s?.Frozen==true?new Color(.6f,.85f,1):Rules.TeamMode?(s?.Team==0?Color.cyan:Color.magenta):s?.Hunter==true?(Prefs.Colorblind?new Color(1,.7f,.15f):new Color(1,.18f,.3f)):new Color(.15f,.85f,.8f);
                if(Mode==TagMode.TeamCrown&&s?.Hunter==true)color=new Color(1,.8f,.15f);a.Body.enabled=a.CloakUntil<=Time.time;if(a.Cosmetics)a.Cosmetics.gameObject.SetActive(a.CloakUntil<=Time.time);a.AccentMaterial.color=color;a.AccentMaterial.EnableKeyword("_EMISSION");a.AccentMaterial.SetColor("_EmissionColor",color*(Prefs.ReducedEffects?.1f:.7f));
                if(a.Trail)a.Trail.emitting=a.WantsTrail&&!Prefs.ReducedEffects&&running&&s?.Eliminated!=true;
                if(a.Rope){a.Rope.enabled=a.GrappleUntil>Time.time;a.Rope.SetPosition(0,a.transform.position+Vector3.up*1.5f);a.Rope.SetPosition(1,a.GrappleAnchor);}
                if(a.Humanoid)a.Humanoid.Present(a,client,s?.Frozen==true,s?.Eliminated==true,running&&countdown<=0&&(!paused||net!=null),Prefs.ReducedEffects,Prefs.FootIK,EnvironmentMask,Time.deltaTime);
                if(a.Footsteps)a.Footsteps.Volume=Prefs.FootstepAudio?volume:0;
                if(a.View){a.View.fieldOfView=Mathf.Lerp(a.View.fieldOfView,fov+(Prefs.SpeedFov&&!Prefs.ReducedEffects&&a.Character.IsInitialized?a.Character.Motor.State.Velocity.magnitude*.3f:0),Time.deltaTime*4);PresentCamera(a,client);}
            }
        }
        void Host()
        {
            ClosePhysicsPlayground();
            if(roomCode.Length<6){status="Choose a room code with at least six letters or digits.";return;}
            try{Disconnect();net=new LanTransport();if(useRelay)net.ConnectRelay(relayAddress,roomCode,true);else net.Listen(Settings.Port);net.Received+=Receive;status=useRelay?"Relay room opened. Share the endpoint and room code.":"Hosting on UDP "+Settings.Port+". Share your host address and room code.";}
            catch(Exception e){status="Could not host: "+e.Message;net?.Dispose();net=null;}
        }
        void Join()
        {
            ClosePhysicsPlayground();
            if(roomCode.Length<6){status="Enter the host room code.";return;}
            try{Disconnect();net=new LanTransport();if(useRelay)net.ConnectRelay(relayAddress,roomCode,false);else net.Connect(address,Settings.Port);net.Received+=Receive;client=true;clientId=-1;lastSnapshot=-1;lastServer=Time.unscaledTime;status="Connecting to "+(useRelay?relayAddress:address)+"â€¦";helloAt=0;}
            catch(Exception e){status="Could not join: "+e.Message;net?.Dispose();net=null;client=false;}
        }
        void Receive(WirePacket p,IPEndPoint source)
        {
            if(ReceiveSession(p,source))return;
            if(!client)
            {
                if(p.kind=="hello")
                {
                    if(net.Peers.TryGetValue(source,out var existing))
                    {
                        if(guestTokens.TryGetValue(existing,out string known)&&known==p.token&&p.room==roomCode){Runners[existing].LastInput=Time.unscaledTime;net.Send(new WirePacket{kind="welcome",id=existing},source);return;}
                        net.Forget(source);Runners[existing].Bot=true;ready.Remove(existing);
                    }
                    if(p.room!=roomCode||string.IsNullOrEmpty(p.token)||p.token.Length>64){net.Send(new WirePacket{kind="reject",message="Check the room code."},source);return;}
                    if(TryReconnect(p,source))return;
                    if(running||Runners.Count>=Settings.MaxPlayers&&!Runners.Any(r=>r.Bot&&!guestTokens.ContainsKey(r.Id))){net.Send(new WirePacket{kind="reject",message="Match in progress or lobby full. Try again from the lobby."},source);return;}
                    var replacement=Runners.FirstOrDefault(r=>r.Bot&&!guestTokens.ContainsKey(r.Id));int id=replacement!=null?replacement.Id:Runners.Count;var guest=replacement??Spawn(id,-1,false,ArenaPreferences.CleanName(p.name));guest.name=ArenaPreferences.CleanName(p.name);guest.Bot=false;Decorate(guest,Mathf.Clamp(p.color,0,19),Mathf.Clamp(p.hat,0,11),p.trail,(Skill)Mathf.Clamp(p.skill,0,23),Mathf.Clamp(p.perk,0,9));guest.LastInput=Time.unscaledTime;partySeries.Wins[id]=0;guestTokens[id]=p.token;ready.Remove(id);net.Peers[source]=id;net.Send(new WirePacket{kind="welcome",id=id},source);
                }
                if(p.kind=="input"&&net.Peers.TryGetValue(source,out int n)&&n<Runners.Count)
                {
                    if(!LobbyPolicy.ValidInput(p.move.x,p.move.y,p.yaw,p.pitch))return;
                    var a=Runners[n];a.Bot=false;a.Yaw=Mathf.Repeat(p.yaw,360);a.Pitch=Mathf.Clamp(p.pitch,-85,85);a.Intent=new MovementInput{Move=Vector2.ClampMagnitude(p.move,1),Yaw=a.Yaw,Pitch=a.Pitch,Held=(InputButtons)(p.held&15),Pressed=InputButtons.None};a.BufferButtons(p.pressed);a.DashBuffered|=p.dash;a.AirDashBuffered|=p.airDash;a.InteractBuffered|=p.interact;a.ShoveBuffered|=p.shove;a.GuardHeld=p.guard;a.LastInput=Time.unscaledTime;
                }
                return;
            }
            if(p.kind=="reject"){status=p.message;Disconnect();return;}
            if(p.kind=="welcome"){net.Session=p.session;clientId=p.id;lastServer=Time.unscaledTime;status="Connected. Waiting for the host to start.";return;}
            if(p.kind!="state"||clientId<0||p.sequence<=lastSnapshot||p.runners==null||p.runners.Length<2||p.runners.Length>12||p.map<0||p.map>=ArenaMaps.Titles.Length||p.mode<0||p.mode>21)return;
            if(p.runners.Where((w,i)=>w==null||w.id!=i||w.skill<0||w.skill>23).Any())return;
            lastSnapshot=p.sequence;lastServer=Time.unscaledTime;Rules.Elapsed=p.elapsed;remoteHill=p.hillIndex;ready.Clear();
            int oldSeed=Settings.MapSeed,oldDensity=Settings.MapDensity,oldStyle=Settings.MapStyle,oldTheme=Settings.MapTheme;
            if(!string.IsNullOrEmpty(p.options))try{JsonUtility.FromJsonOverwrite(p.options,Settings);Settings.Validate();}catch(ArgumentException){return;}
            if((int)MapChoice!=p.map||oldSeed!=Settings.MapSeed||oldDensity!=Settings.MapDensity||oldStyle!=Settings.MapStyle||oldTheme!=Settings.MapTheme){MapChoice=(ArenaMap)p.map;ClearRunners();BuildMap();}
            if(Runners.Count!=p.runners.Length||!Runners.Any(a=>a.Id==clientId&&a.LocalSlot==0))
            {
                ClearRunners();localCount=1;foreach(var w in p.runners)Spawn(w.id,w.id==clientId?0:-1,false,w.name);
            }
            bool newRound=matchId!=p.match;matchId=p.match;bool wasRunning=running;running=p.running;countdown=p.countdown;Mode=(TagMode)p.mode;Rules.Mode=Mode;Rules.Remaining=p.remaining;Rules.Fuse=p.fuse;Rules.Finished=p.finished;Rules.Event=p.message;Rules.Outcome=p.outcome;Rules.WinningTeam=p.winningTeam;Rules.Players.Clear();
            foreach(var w in p.runners)
            {
                var a=Runners[w.id];if((int)a.PerkChoice!=w.perk||a.SuitColor!=w.color||a.Headgear!=w.hat||a.SkillChoice!=(Skill)w.skill||a.WantsTrail!=w.trail)Decorate(a,w.color,w.hat,w.trail,(Skill)w.skill,w.perk);
                a.name=ArenaPreferences.CleanName(w.name);a.Bot=w.bot;a.AttackReady=Time.time+(MatchRules.Finite(w.shoveCooldown)?Mathf.Clamp(w.shoveCooldown,0,1):0);a.PoseState=Mathf.Clamp(w.stance,0,9);a.PoseCrouched=w.crouched;a.PoseGrounded=w.grounded;a.Guarding=w.guarding;a.AttackPoseUntil=Time.time+(MatchRules.Finite(w.attack)?Mathf.Clamp(w.attack,0,.25f):0);a.Momentum=w.momentum;a.ZipUntil=Time.time+w.zip;a.CloakUntil=Time.time+w.cloak;a.SlowUntil=Time.time+w.slow;a.MagnetUntil=Time.time+w.magnet;a.AnchorUntil=Time.time+w.anchorTime;a.JetUntil=Time.time+w.jet;if(w.ready)ready.Add(w.id);a.NetworkTarget=w.position;a.NetworkYaw=w.yaw;a.Energy=w.energy;a.RevealUntil=Time.time+w.reveal;a.GrappleUntil=Time.time+w.grapple;a.GrappleAnchor=w.anchor;a.Collected=w.collected;a.SkillUses=w.uses;
                a.DashReady=Time.time+w.dash;a.ShieldUntil=Time.time+w.shield;a.SpeedUntil=Time.time+w.speed;if(a.LocalSlot<0)a.Yaw=w.yaw;
                Rules.Players.Add(new RunnerState{Id=w.id,Name=w.name,Score=w.score,Tags=w.tags,Rescues=w.rescues,Team=w.team,Streak=w.streak,Hunter=w.hunter,Frozen=w.frozen,Eliminated=w.eliminated,Protection=w.protection,Checkpoints=w.checkpoints,Respawn=w.respawn,RescueProgress=w.rescue,RescueRequired=w.rescueRequired,Orbs=w.orbs,ZonePressure=w.zonePressure});
            }
            ApplyAscensionSnapshot(p);ApplyFinalFields(p.fields);
            if(p.pickups!=null)for(int i=0;i<Mathf.Min(p.pickups.Length,pickups.Count);i++)pickups[i].Ready=Time.time+p.pickups[i];
            if(wasRunning&&!running)localReady=false;
            if((!wasRunning||newRound)&&running){localVote=-1;paused=false;recorded=false;Lock(true);}
        }
        void Disconnect(){partySeries.Reset();vote=new PartyVote(new[]{0,1,28});localVote=-1;ready.Clear();guestTokens.Clear();localReady=false;net?.Dispose();net=null;client=false;clientId=-1;sequence=0;lastSnapshot=-1;Lobby();}
        void Tone(float hz,float seconds)
        {
            if(!sound||volume<=0)return;int length=(int)(22050*seconds);var data=new float[length];for(int i=0;i<length;i++)data[i]=Mathf.Sin(i*hz*2*Mathf.PI/22050)*(.1f*(1-(float)i/length));var clip=AudioClip.Create("Arena cue",length,1,22050,false);clip.SetData(data,0);audioSource.PlayOneShot(clip,volume);Destroy(clip,seconds+1);
        }
        void OnDestroy(){if(physicsLab)Destroy(physicsLab.gameObject);ClearFinalFields();if(fieldMaterial)Destroy(fieldMaterial);EndTrial();net?.Dispose();foreach(var p in pickups)if(p.Material)Destroy(p.Material);if(panel)Destroy(panel);if(buttonTex)Destroy(buttonTex);if(Settings)Destroy(Settings);Lock(false);}
    }
}


