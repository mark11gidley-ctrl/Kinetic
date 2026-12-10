using System.Linq;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        public int TeamCircuitActive(int team)
        {
            var members=Runners.Where(r=>Rules.Players[r.Id].Team==team).OrderBy(r=>r.Id).ToArray();if(members.Length==0)return -1;
            int progress=Rules.Players.Where(p=>p.Team==team).Sum(p=>p.Checkpoints);return members[progress/8%members.Length].Id;
        }
        public Vector3 TeamCircuitGoal(ArenaRunner a)
        {
            int team=Rules.Players[a.Id].Team;var members=Runners.Where(r=>Rules.Players[r.Id].Team==team).OrderBy(r=>r.Id).ToArray();
            int progress=Rules.Players.Where(p=>p.Team==team).Sum(p=>p.Checkpoints);int active=members[progress/8%members.Length].Id;
            return a.Id==active?Course[progress%8]:Course[7]+new Vector3(team==0?-3:3,0,a.Id/2*1.5f);
        }
        void TickFinalObjectives(float dt)
        {
            if(Mode!=TagMode.TeamCircuit||Rules.Finished)return;
            for(int team=0;team<2;team++)
            {
                var members=Runners.Where(r=>Rules.Players[r.Id].Team==team).OrderBy(r=>r.Id).ToArray();if(members.Length==0)continue;
                int progress=Rules.Players.Where(p=>p.Team==team).Sum(p=>p.Checkpoints);var active=members[progress/8%members.Length];
                if(Vector3.Distance(active.transform.position,Course[progress%8])<2.6f)Rules.AddObjective(active.Id,10);
            }
        }
        void DrawFinalHud(Rect v,ArenaRunner a,RunnerState p)
        {
            string buffs=(a.CloakUntil>Time.time?"CLOAK ":"")+(a.AnchorUntil>Time.time?"ANCHOR "+Mathf.CeilToInt(a.AnchorUntil-Time.time)+"s ":"")+(a.JetUntil>Time.time?"ROCKET BOOTS ":"")+(a.MagnetUntil>Time.time?"MAGNET ":"")+(a.SlowUntil>Time.time?"SLOWED":"");
            if(buffs.Length>0)GUI.Label(new Rect(v.x+20,v.y+265,500,28),buffs,small);
            if(Mode==TagMode.TeamCircuit)
            {
                int active=TeamCircuitActive(p.Team),gate=Rules.Players.Where(x=>x.Team==p.Team).Sum(x=>x.Checkpoints)%8;
                GUI.Label(new Rect(v.x+20,v.y+295,550,28),active==a.Id?"YOUR TURN / GATE "+(gate+1):active>=0?"BATON / "+Runners[active].name:"WAITING",small);
                var point=a.View.WorldToViewportPoint(Course[gate]+Vector3.up*4);if(point.z>0&&point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1)GUI.Label(new Rect(v.x+point.x*v.width-55,v.y+(1-point.y)*v.height,170,28),"TEAM GATE "+(gate+1),small);
            }
            if(Mode==TagMode.TeamCrown)GUI.Label(new Rect(v.x+20,v.y+295,500,28),p.Hunter?"YOU CARRY THE TEAM CROWN":"STEAL THE ENEMY CROWN",small);
            if(Mode==TagMode.Overclock)GUI.Label(new Rect(v.x+20,v.y+295,500,28),"NEXT HUNTER ROTATION / "+(20-Mathf.FloorToInt(Rules.Elapsed)%20)+"s",small);
        }
    }
}
