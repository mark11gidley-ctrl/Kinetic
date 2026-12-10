using System;
using System.Linq;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        public readonly Vector3[] Course={new Vector3(-32,0,0),new Vector3(-32,0,32),new Vector3(0,0,32),new Vector3(32,0,32),new Vector3(32,0,0),new Vector3(32,0,-32),new Vector3(0,0,-32),new Vector3(-32,0,-32)};
        public int HillIndex=>client?Mathf.Clamp(remoteHill,0,3):(int)(Rules.Elapsed/30)%4;
        public Vector3 HillPosition=>Course[new[]{0,2,4,6}[HillIndex]];
        GameObject objectiveRoot;Renderer[] courseFrames;Renderer hillFrame;
        void BuildObjectiveVisuals()
        {
            objectiveRoot=new GameObject("Objectives");objectiveRoot.transform.SetParent(Map.transform);
            courseFrames=new Renderer[Course.Length];var material=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));material.color=Color.cyan;
            // This material is owned by the map for deterministic cleanup.
            var owner=objectiveRoot.AddComponent<ArenaMaterialOwner>();owner.Material=material;
            for(int i=0;i<Course.Length;i++)
            {
                var gate=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(gate.GetComponent<Collider>());gate.name="Checkpoint "+(i+1);gate.transform.SetParent(objectiveRoot.transform);gate.transform.position=Course[i]+Vector3.up*3.5f;gate.transform.localScale=new Vector3(4,.2f,.3f);gate.GetComponent<Renderer>().sharedMaterial=material;courseFrames[i]=gate.GetComponent<Renderer>();
            }
            var hill=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(hill.GetComponent<Collider>());hill.name="Rotating hill";hill.transform.SetParent(objectiveRoot.transform);hill.transform.localScale=new Vector3(8,.03f,8);hillFrame=hill.GetComponent<Renderer>();hillFrame.sharedMaterial=material;BuildAscensionVisuals(material);
        }
        void TickObjectives(float dt)
        {
            TickAscension(dt);TickFinalObjectives(dt);
            if(Mode==TagMode.Hill)
            {
                var occupants=Runners.Where(a=>!Rules.Players[a.Id].Eliminated&&!Rules.Players[a.Id].Frozen&&Vector3.Distance(a.transform.position,HillPosition)<4&&!Physics.Linecast(a.transform.position+Vector3.up,HillPosition+Vector3.up,EnvironmentMask)).ToArray();
                if(occupants.Length==1)Rules.AddObjective(occupants[0].Id,dt*3);
                Rules.Event=occupants.Length>1?"HILL CONTESTED":occupants.Length==1?occupants[0].name+" controls the hill":"Capture the highlighted hill";
            }
            if(Mode==TagMode.Checkpoint)
                foreach(var a in Runners){var p=Rules.Players[a.Id];if(Vector3.Distance(a.transform.position,Course[p.Checkpoints%Course.Length])<2.6f)Rules.AddObjective(a.Id,10);}
        }
        void OnTag(ArenaRunner attacker,ArenaRunner target)
        {
            FinalOnTag(attacker,target);DropFlag(target);if(Mode!=TagMode.Hill)return;var direction=target.transform.position-attacker.transform.position;direction.y=0;
            target.Character.Motor.Launch(direction.normalized*9+Vector3.up*5,.25f,target.Intent);
        }
        void Stomp(ArenaRunner source)
        {
            foreach(var other in Runners)
            {
                if(other==source||Rules.Players[other.Id].Eliminated||Rules.Players[other.Id].Frozen||Vector3.Distance(source.transform.position,other.transform.position)>5)continue;
                if(Rules.TeamMode&&Rules.Players[other.Id].Team==Rules.Players[source.Id].Team)continue;
                if(Physics.Linecast(source.transform.position+Vector3.up,other.transform.position+Vector3.up,EnvironmentMask))continue;
                var direction=other.transform.position-source.transform.position;direction.y=0;other.Character.Motor.Launch(direction.normalized*8+Vector3.up*5,.2f,other.Intent);
            }
        }
        void UpdateObjectives()
        {
            if(!objectiveRoot)return;UpdateAscensionVisuals();bool gates=running&&(Mode==TagMode.Checkpoint||Mode==TagMode.TeamCircuit||trialActive);foreach(var frame in courseFrames)frame.enabled=gates;
            hillFrame.enabled=running&&Mode==TagMode.Hill&&!trialActive;hillFrame.transform.position=HillPosition+Vector3.up*.03f;
        }
        void DrawTelemetry(Rect v,ArenaRunner a,RunnerState p)
        {
            DrawFinalHud(v,a,p);DrawAscensionHud(v,a,p);float speed=client?0:a.Character.IsInitialized?a.Character.Motor.State.Velocity.magnitude:0;
            GUI.Label(new Rect(v.x+24,v.yMax-117,400,25),(client?"REMOTE MOVEMENT":speed.ToString("0.0")+" m/s")+" / FLOW "+(int)a.Momentum+(p.Protection>0?" / IMMUNE "+p.Protection.ToString("0.0"):""),small);
            GUI.color=new Color(.08f,.13f,.19f);GUI.DrawTexture(new Rect(v.x+24,v.yMax-85,220,9),Texture2D.whiteTexture);GUI.color=a.Energy<25?Color.yellow:Color.cyan;GUI.DrawTexture(new Rect(v.x+24,v.yMax-85,220*Mathf.Clamp01(a.Energy/Settings.MaxStamina),9),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(v.x+24,v.yMax-66,400,25),"Q / RB air dash"+(net!=null&&client?" / "+Mathf.RoundToInt(pingMs)+" ms":""),small);
            if(p.Frozen)GUI.Label(new Rect(v.center.x-120,v.center.y+90,250,25),"RESCUE "+Mathf.RoundToInt(p.RescueProgress/(p.RescueRequired>0?p.RescueRequired:Settings.RescueSeconds)*100)+"%",label);
            if(p.Eliminated&&Rules.RespawningMode)GUI.Label(new Rect(v.center.x-140,v.center.y+90,280,25),"RESPAWN "+Mathf.CeilToInt(p.Respawn),label);
            if(Mode==TagMode.Hill||Mode==TagMode.Checkpoint||trialActive)
            {
                var target=Mode==TagMode.Hill?HillPosition:Course[trialActive?trial.NextGate:p.Checkpoints%Course.Length];var point=a.View.WorldToViewportPoint(target+Vector3.up*4);
                string text=Mode==TagMode.Hill?"HILL":"GATE "+((trialActive?trial.NextGate:p.Checkpoints%Course.Length)+1);
                GUI.Label(new Rect(v.x+18,v.y+142,380,28),text+" / "+Mathf.RoundToInt(Vector3.Distance(a.transform.position,target))+" m",label);
                if(point.z>0&&point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1)GUI.Label(new Rect(v.x+point.x*v.width-50,v.y+(1-point.y)*v.height,170,30),text,label);
            }
        }
    }
}


