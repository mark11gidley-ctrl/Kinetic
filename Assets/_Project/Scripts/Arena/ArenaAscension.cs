using System;
using System.Linq;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        CaptureFlags flags=new CaptureFlags();readonly Vector3[] flagDrops=new Vector3[2];
        Renderer[] flagModels,orbModels;Renderer bankModel;LineRenderer zoneLine;
        float[] orbReady=new float[7];PartyVote vote=new PartyVote(new[]{1,3,28});readonly PartySeries partySeries=new PartySeries();
        int localVote=-1,remoteSeriesRounds;int[] remoteSeriesWins=new int[12],remoteVotes=new int[3];
        Vector3 FlagBase(int team)=>new Vector3(team==0?-32:32,0,0);
        Vector3 FlagPosition(int flag)=>flags.Carrier[flag]>=0&&flags.Carrier[flag]<Runners.Count?Runners[flags.Carrier[flag]].transform.position:flags.Dropped[flag]?flagDrops[flag]:FlagBase(flag);
        Vector3 OrbPosition(int index)=>Course[index+1];
        void PrepareAscensionRound()
        {
            ClearFinalFields();flags=new CaptureFlags();Array.Clear(orbReady,0,orbReady.Length);localVote=-1;remoteVotes=new int[3];vote=new PartyVote(new[]{FinalCatalog.NextAuthored((int)MapChoice,1),FinalCatalog.NextAuthored((int)MapChoice,3),28});
            if(partySeries.Rounds>=Settings.SeriesLength)partySeries.Reset();
        }
        void BuildAscensionVisuals(Material material)
        {
            Renderer Make(string name,PrimitiveType primitive,Vector3 scale,Color color)
            {
                var o=GameObject.CreatePrimitive(primitive);o.name=name;Destroy(o.GetComponent<Collider>());o.transform.SetParent(objectiveRoot.transform);o.transform.localScale=scale;
                var renderer=o.GetComponent<Renderer>();renderer.sharedMaterial=material;var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",color);props.SetColor("_Color",color);renderer.SetPropertyBlock(props);return renderer;
            }
            flagModels=new Renderer[2];for(int i=0;i<2;i++)flagModels[i]=Make("Team flag "+i,PrimitiveType.Cube,new Vector3(.9f,1.8f,.2f),i==0?Color.cyan:Color.magenta);
            orbModels=new Renderer[7];for(int i=0;i<orbModels.Length;i++)orbModels[i]=Make("Objective orb "+i,PrimitiveType.Sphere,Vector3.one*.6f,Color.yellow);
            bankModel=Make("Orb bank",PrimitiveType.Cylinder,new Vector3(5,.05f,5),Color.yellow);
            zoneLine=new GameObject("Safe zone boundary").AddComponent<LineRenderer>();zoneLine.transform.SetParent(objectiveRoot.transform);zoneLine.sharedMaterial=material;zoneLine.loop=true;zoneLine.positionCount=64;zoneLine.startWidth=zoneLine.endWidth=.14f;
        }
        void UpdateAscensionVisuals()
        {
            if(flagModels==null)return;
            for(int i=0;i<2;i++){flagModels[i].enabled=running&&!trialActive&&(Mode==TagMode.Capture||Mode==TagMode.Heist);flagModels[i].transform.position=(Mode==TagMode.Heist?FlagBase(i):FlagPosition(i))+Vector3.up*1.7f;}
            for(int i=0;i<orbModels.Length;i++){orbModels[i].enabled=running&&!trialActive&&(Mode==TagMode.OrbRush||Mode==TagMode.Heist)&&orbReady[i]<=Time.time;orbModels[i].transform.position=OrbPosition(i)+Vector3.up*1.2f;}
            bankModel.enabled=running&&!trialActive&&(Mode==TagMode.OrbRush||Mode==TagMode.Heist);bankModel.transform.position=Course[0]+Vector3.up*.08f;
            zoneLine.enabled=running&&!trialActive&&(Mode==TagMode.ZoneSurvival||Mode==TagMode.TeamZone);float radius=ShrinkingZone.Radius(Rules.Elapsed,Settings.RoundSeconds);for(int i=0;i<64;i++){float angle=i*Mathf.PI*2/64;zoneLine.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,.12f,Mathf.Sin(angle)*radius));}
        }
        void DropFlag(ArenaRunner player)
        {
            player.ZipUntil=0;if(Mode==TagMode.Capture){int flag=flags.Drop(player.Id);if(flag>=0)flagDrops[flag]=player.transform.position;}
            if((Mode==TagMode.OrbRush||Mode==TagMode.Heist)&&player.Id<Rules.Players.Count)Rules.Players[player.Id].Orbs=0;
        }
        void TickAscension(float dt)
        {
            if(Rules.Finished)return;
            if(Mode==TagMode.Capture)
            {
                flags.Tick(dt);
                foreach(var a in Runners)
                {
                    var p=Rules.Players[a.Id];if(p.Eliminated){DropFlag(a);continue;}
                    for(int i=0;i<2;i++)if(flags.Carrier[i]<0&&Vector3.Distance(a.transform.position,FlagPosition(i))<2.2f)
                    {var touch=flags.Touch(a.Id,p.Team,i);if(touch!=FlagTouch.None)Rules.Event=a.name+(touch==FlagTouch.Taken?" took the enemy flag":" returned the flag");}
                    if(Vector3.Distance(a.transform.position,FlagBase(p.Team))<2.2f&&flags.Capture(a.Id,p.Team)){Rules.AddObjective(a.Id,50);Rules.Event=a.name+" captured the flag";}
                }
            }
            else if(Mode==TagMode.OrbRush||Mode==TagMode.Heist)
            {
                foreach(var a in Runners)
                {
                    var p=Rules.Players[a.Id];if(p.Eliminated)continue;
                    for(int i=0;i<7;i++)if(p.Orbs<5&&Time.time>=orbReady[i]&&Vector3.Distance(a.transform.position,OrbPosition(i))<(a.MagnetUntil>Time.time?5:2.5f)&&!Physics.Linecast(a.transform.position+Vector3.up,OrbPosition(i)+Vector3.up,EnvironmentMask)){p.Orbs++;orbReady[i]=Time.time+8;}
                    if(p.Orbs>0&&Vector3.Distance(a.transform.position,Mode==TagMode.Heist?FlagBase(p.Team):Course[0])<2.5f){int deposit=p.Orbs;p.Orbs=0;Rules.AddObjective(a.Id,deposit*5);Rules.Event=a.name+" banked "+deposit+" orbs";}
                }
            }
            else if(Mode==TagMode.ZoneSurvival||Mode==TagMode.TeamZone)
            {
                float radius=ShrinkingZone.Radius(Rules.Elapsed,Settings.RoundSeconds);var eliminated=new System.Collections.Generic.List<int>();
                foreach(var a in Runners){var p=Rules.Players[a.Id];if(p.Eliminated)continue;var v=a.transform.position;bool outside=new Vector2(v.x,v.z).magnitude>radius;p.ZonePressure=ShrinkingZone.Exposure(p.ZonePressure,outside,dt);if(p.ZonePressure>=4)eliminated.Add(a.Id);}
                Rules.ResolveZoneEliminations(eliminated.ToArray());
            }
        }
        public Vector3 AscensionBotGoal(ArenaRunner a)
        {
            var p=Rules.Players[a.Id];if(Mode==TagMode.Capture){if(flags.Carrier[1-p.Team]==a.Id)return FlagBase(p.Team);if(flags.Dropped[p.Team])return FlagPosition(p.Team);return FlagPosition(1-p.Team);}
            if(Mode==TagMode.OrbRush||Mode==TagMode.Heist){if(p.Orbs>=3)return Mode==TagMode.Heist?FlagBase(p.Team):Course[0];int nearest=-1;float distance=float.MaxValue;for(int i=0;i<7;i++)if(orbReady[i]<=Time.time){float d=(OrbPosition(i)-a.transform.position).sqrMagnitude;if(d<distance){distance=d;nearest=i;}}return nearest>=0?OrbPosition(nearest):Mode==TagMode.Heist?FlagBase(p.Team):Course[0];}
            return new Vector3(Mathf.Sin(a.Id*2)*5,0,Mathf.Cos(a.Id*2)*5);
        }
        void RecordSeries(){if(client||Settings.Practice||trialActive||Rules.Players.Count<2)return;partySeries.Record(matchId,Rules.Players.Select(p=>Rules.IsWinner(p.Id)).ToArray());}
        void CastVote(int option)
        {
            localVote=option;if(client)net.Send(new WirePacket{kind="vote",map=option});else vote.Cast(0,option);
        }
        void PartyPanel()
        {
            Heading("PARTY SERIES / NEXT MAP");int rounds=client?remoteSeriesRounds:partySeries.Rounds;var wins=client?remoteSeriesWins:partySeries.Wins;
            GUILayout.Label("ROUND "+rounds+" / "+Settings.SeriesLength+(rounds>=Settings.SeriesLength?" / SERIES COMPLETE":""),label);
            foreach(var r in Runners.OrderByDescending(r=>wins.Length>r.Id?wins[r.Id]:0).Take(4))GUILayout.Label(r.name+" / "+(wins.Length>r.Id?wins[r.Id]:0)+" round wins",small);
            var counts=client?remoteVotes:vote.Counts;var candidates=new[]{FinalCatalog.NextAuthored((int)MapChoice,1),FinalCatalog.NextAuthored((int)MapChoice,3),28};
            GUILayout.BeginHorizontal();for(int i=0;i<3;i++)if(Button((localVote==i?"[VOTED] ":"")+ArenaMaps.Titles[candidates[i]]+" / "+(counts.Length>i?counts[i]:0)))CastVote(i);GUILayout.EndHorizontal();
            GUI.enabled=!client;if(Button("NEXT VOTED MAP / KEEP PARTY")){int map=vote.WinningMap;MapChoice=(ArenaMap)map;BuildMap();StartNext(false);}GUI.enabled=true;
            GUILayout.Label("One vote per connected player; clicking another option replaces it. Ties use the first tied option. Round wins are session-local; a new series begins after the configured round count.",small);
        }
        AscensionFrame AscensionSnapshot()=>new AscensionFrame{flag0=FlagPosition(0),flag1=FlagPosition(1),carrier0=flags.Carrier[0],carrier1=flags.Carrier[1],drop0=flags.Dropped[0],drop1=flags.Dropped[1],return0=flags.ReturnIn[0],return1=flags.ReturnIn[1],orbWait=orbReady.Select(t=>Mathf.Max(0,t-Time.time)).ToArray(),seriesRounds=partySeries.Rounds,seriesWins=(int[])partySeries.Wins.Clone(),votes=vote.Counts};
        void ApplyAscensionSnapshot(WirePacket packet)
        {
            var f=packet.ascension;if(f==null)return;flags.Carrier[0]=f.carrier0;flags.Carrier[1]=f.carrier1;flags.Dropped[0]=f.drop0;flags.Dropped[1]=f.drop1;flagDrops[0]=f.flag0;flagDrops[1]=f.flag1;flags.ReturnIn[0]=f.return0;flags.ReturnIn[1]=f.return1;
            if(f.orbWait!=null&&f.orbWait.Length==7)for(int i=0;i<7;i++)orbReady[i]=Time.time+Mathf.Max(0,f.orbWait[i]);remoteSeriesRounds=f.seriesRounds;remoteSeriesWins=f.seriesWins??new int[12];remoteVotes=f.votes??new int[3];
        }
        void DrawAscensionHud(Rect v,ArenaRunner a,RunnerState p)
        {
            if(Mode==TagMode.OrbRush||Mode==TagMode.Heist)GUI.Label(new Rect(v.x+20,v.y+175,380,28),"CARRY "+p.Orbs+(Mode==TagMode.Heist?" / 5 / BANK at your team base":" / 5 / BANK at gate 1"),label);
            if(Mode==TagMode.Capture)GUI.Label(new Rect(v.x+20,v.y+175,450,28),(flags.Carrier[1-p.Team]==a.Id?"RETURN THE FLAG TO YOUR BASE":"CAPTURE THE ENEMY FLAG")+" / TEAM "+p.Team,label);
            if(Mode==TagMode.ZoneSurvival||Mode==TagMode.TeamZone)GUI.Label(new Rect(v.x+20,v.y+175,420,28),"SAFE RADIUS "+Mathf.RoundToInt(ShrinkingZone.Radius(Rules.Elapsed,Settings.RoundSeconds))+"m / EXPOSURE "+p.ZonePressure.ToString("0.0")+" / 4s",label);
            if(a.ZipUntil>Time.time)GUI.Label(new Rect(v.x+20,v.y+205,380,28),"ZIPLINE / F to release",label);
            else if(Settings.Traversal&&Settings.Ziplines&&Map.ZipStarts.Any(start=>Vector3.Distance(a.transform.position,start)<2.6f))GUI.Label(new Rect(v.x+20,v.y+205,400,28),"F / gamepad west: ride cable",label);
            if(Settings.Traversal&&Settings.GravityBubbles&&Map.GravityZones.Any(zone=>Vector3.Distance(a.transform.position,zone)<4))GUI.Label(new Rect(v.x+20,v.y+235,380,28),"LOW GRAVITY ZONE",small);
        }
    }
}
