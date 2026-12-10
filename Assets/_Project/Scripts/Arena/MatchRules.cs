using System;
using System.Collections.Generic;
using System.Linq;
namespace ParkourTag.Arena
{
    public enum TagMode { Classic, Infection, Freeze, HotPotato, Crown, TeamTag, Survival, Bounty, Juggernaut, Hill, Checkpoint, Capture, OrbRush, ZoneSurvival, TeamFreeze, TeamCrown, Heist, Overclock, Vampire, Knockout, TeamCircuit, TeamZone }
    [Serializable] public sealed class RunnerState
    {
        public int Id, Tags, Rescues, Team, Streak, BestStreak, Checkpoints, Orbs; public string Name;
        public bool Hunter, Frozen, Eliminated;
        public float Score, Protection, RescueProgress, Respawn, ZonePressure, RescueRequired;
    }
    // Pure match state. Only the authority changes it; presentation never decides a tag.
    public sealed class MatchRules
    {
        public readonly List<RunnerState> Players = new List<RunnerState>();
        public TagMode Mode; public float Remaining, Fuse, Elapsed;
        public bool Finished; public string Event = "Get ready";
        public string Outcome=""; public float ScoreLimit; public int WinningTeam=-1;
        public bool Combos=true; public bool RespawningMode=>Mode==TagMode.Bounty||Mode==TagMode.Juggernaut||Mode==TagMode.Capture||Mode==TagMode.Heist;
        public bool TeamMode=>Mode==TagMode.TeamTag||Mode==TagMode.Capture||Mode==TagMode.Heist||Mode==TagMode.TeamFreeze||Mode==TagMode.TeamCrown||Mode==TagMode.TeamCircuit||Mode==TagMode.TeamZone;
        float protection, fuseLength,nextRotation=20;
        public void Begin(IEnumerable<string> names, TagMode mode, float seconds, float immunity, float potatoFuse, float scoreLimit=0, int firstHunter=0)
        {
            if(!Enum.IsDefined(typeof(TagMode),mode))throw new ArgumentOutOfRangeException(nameof(mode));
            if(!Finite(seconds)||seconds<=0||!Finite(immunity)||immunity<0||!Finite(potatoFuse)||potatoFuse<=0||!Finite(scoreLimit)||scoreLimit<0)throw new ArgumentException("Invalid match settings.");
            Players.Clear(); int id=0;
            foreach (var name in names) {Players.Add(new RunnerState {Id=id,Team=id%2,Name=name,Protection=immunity});id++;}
            if (Players.Count<2) throw new ArgumentException("A match requires at least two runners.");
            Mode=mode; Remaining=seconds; protection=immunity; Fuse=fuseLength=potatoFuse;
            Finished=false; Elapsed=0;nextRotation=20; ScoreLimit=scoreLimit; WinningTeam=-1;Outcome="";
            int hunter=((firstHunter%Players.Count)+Players.Count)%Players.Count;Players[hunter].Hunter=true;
            if(mode==TagMode.TeamTag||mode==TagMode.Bounty||mode==TagMode.Hill||mode==TagMode.Checkpoint||mode==TagMode.Capture||mode==TagMode.OrbRush||mode==TagMode.ZoneSurvival||mode==TagMode.TeamFreeze||mode==TagMode.Heist||mode==TagMode.Vampire||mode==TagMode.Knockout||mode==TagMode.TeamCircuit||mode==TagMode.TeamZone)foreach(var p in Players)p.Hunter=false;
            if (mode==TagMode.Freeze && Players.Count>=6) Players[(hunter+Players.Count/2)%Players.Count].Hunter=true;
            Event=mode==TagMode.HotPotato?"Pass the charge before it detonates!":"The chase is on";
        }
        public static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
        public bool CanTag(int from,int to)
        {
            if (Finished || from==to || from<0 || to<0 || from>=Players.Count || to>=Players.Count) return false;
            var a=Players[from]; var b=Players[to];
            if(a.Frozen||a.Eliminated||b.Frozen||b.Eliminated||a.Protection>0||b.Protection>0)return false;
            if(Mode==TagMode.TeamCrown)return a.Team!=b.Team&&b.Hunter;
            if(Mode==TagMode.Crown)return !a.Hunter&&b.Hunter;
            if(Mode==TagMode.Checkpoint||Mode==TagMode.ZoneSurvival||Mode==TagMode.TeamCircuit)return false;
            if(Mode==TagMode.Bounty||Mode==TagMode.Hill||Mode==TagMode.OrbRush||Mode==TagMode.Vampire||Mode==TagMode.Knockout)return true;
            if(Mode==TagMode.Juggernaut)return a.Hunter!=b.Hunter;
            if(TeamMode)return a.Team!=b.Team;
            return a.Hunter&&!b.Hunter;
        }
        public bool Tag(int from, int to)
        {
            if(!CanTag(from,to))return false;
            var a=Players[from];var b=Players[to];int victimStreak=b.Streak;
            a.Tags++;a.Streak++;a.BestStreak=Math.Max(a.BestStreak,a.Streak);b.Streak=0;
            if(Mode==TagMode.Vampire){float stolen=Math.Min(10,b.Score);b.Score-=stolen;a.Score+=stolen;}
            a.Score+=Mode==TagMode.Vampire?2:Mode==TagMode.Heist?2:Mode==TagMode.TeamCrown?0:Mode==TagMode.Capture?2:Mode==TagMode.Crown||Mode==TagMode.Hill||Mode==TagMode.OrbRush?0:Mode==TagMode.Juggernaut&&!a.Hunter?30:10+(Combos?Math.Min(4,a.Streak-1)*2:0); b.Protection=protection;
            if(Mode==TagMode.Classic || Mode==TagMode.HotPotato||Mode==TagMode.Overclock) {a.Hunter=false; b.Hunter=true; a.Protection=protection;}
            else if(Mode==TagMode.Infection) b.Hunter=true;
            else if(Mode==TagMode.Freeze||Mode==TagMode.TeamFreeze)b.Frozen=true;
            else if(Mode==TagMode.Crown||Mode==TagMode.TeamCrown){a.Hunter=true;b.Hunter=false;a.Protection=protection;}
            else if(Mode==TagMode.TeamTag)a.Protection=protection;
            else if(Mode==TagMode.Survival||Mode==TagMode.Knockout||Mode==TagMode.TeamZone)b.Eliminated=true;
            else if(Mode==TagMode.Bounty){a.Score+=Math.Min(20,victimStreak*2);b.Eliminated=true;b.Respawn=3;}
            else if(Mode==TagMode.Juggernaut){if(b.Hunter){b.Hunter=false;a.Hunter=true;a.Protection=protection;}else{b.Eliminated=true;b.Respawn=3;}}
            else if(Mode==TagMode.Capture){b.Eliminated=true;b.Respawn=3;}
            else if(Mode==TagMode.OrbRush)b.Orbs=0;
            else if(Mode==TagMode.Heist){b.Orbs=0;b.Eliminated=true;b.Respawn=3;}
            else if(Mode==TagMode.Vampire)a.Protection=protection;
            else if(Mode==TagMode.Hill)b.Protection=Math.Max(2,protection);
            Event=a.Name+" tagged "+b.Name; CheckEnd(); return true;
        }
        public bool Rescue(int helper, int target, float dt, float required)
        {
            if(Finished || (Mode!=TagMode.Freeze&&Mode!=TagMode.TeamFreeze) || helper==target || helper<0||target<0||helper>=Players.Count||target>=Players.Count||!Finite(dt)||dt<=0||!Finite(required)||required<=0) return false;
            var a=Players[helper]; var b=Players[target];
            if(a.Frozen||a.Eliminated||!b.Frozen||Mode==TagMode.Freeze&&a.Hunter||Mode==TagMode.TeamFreeze&&a.Team!=b.Team)return false;
            b.RescueRequired=required;b.RescueProgress+=dt;
            if(b.RescueProgress<required) return false;
            b.Frozen=false; b.RescueProgress=0; b.Protection=protection; a.Rescues++; a.Score+=15;
            Event=a.Name+" rescued "+b.Name; return true;
        }
        public void Tick(float dt)
        {
            if(Finished) return;
            if(!Finite(dt)||dt<=0)return;
            dt=Math.Min(dt,Remaining); Remaining=Math.Max(0,Remaining-dt); Elapsed+=dt;
            foreach(var p in Players) {if(p.Eliminated&&RespawningMode)p.Respawn=Math.Max(0,p.Respawn-dt);p.Protection=Math.Max(0,p.Protection-dt); if(!p.Eliminated&&!p.Frozen){if(Mode==TagMode.Crown||Mode==TagMode.TeamCrown){if(p.Hunter)p.Score+=dt*2;}else if(Mode==TagMode.Juggernaut){if(p.Hunter)p.Score+=dt;}else if(Mode!=TagMode.TeamTag&&Mode!=TagMode.Bounty&&Mode!=TagMode.Hill&&Mode!=TagMode.Checkpoint&&Mode!=TagMode.Capture&&Mode!=TagMode.OrbRush&&Mode!=TagMode.TeamFreeze&&Mode!=TagMode.TeamCircuit&&Mode!=TagMode.Heist&&!p.Hunter)p.Score+=dt;}}
            if(Mode==TagMode.HotPotato)
            {
                Fuse-=dt;
                if(Fuse<=0)
                {
                    var carrier=Players.FirstOrDefault(p=>p.Hunter&&!p.Eliminated);
                    if(carrier!=null) {carrier.Eliminated=true; carrier.Hunter=false; Event=carrier.Name+" was eliminated";}
                    var next=Players.FirstOrDefault(p=>!p.Eliminated);
                    if(next!=null) {next.Hunter=true; next.Protection=protection;}
                    Fuse=fuseLength;
                }
            }
            if(Mode==TagMode.Overclock)while(Elapsed>=nextRotation){int current=Players.FindIndex(p=>p.Hunter);foreach(var p in Players)p.Hunter=false;var next=Players[(current+1+Players.Count)%Players.Count];next.Hunter=true;next.Protection=protection;nextRotation+=20;Event="Overclock: hunter rotation";}
            CheckEnd(); if(!Finished&&Remaining<=0)
            {
                Finished=true;
                Outcome=Mode==TagMode.Freeze||Mode==TagMode.Infection||Mode==TagMode.Survival?"Runners survived the clock":"Time limit reached";
                if(TeamMode)DecideTeam();Event=Outcome;
            }
        }
        public void AddObjective(int id,float amount)
        {
            if(Finished||id<0||id>=Players.Count||!Finite(amount)||amount<=0||Players[id].Eliminated)return;
            if(Mode!=TagMode.Hill&&Mode!=TagMode.Checkpoint&&Mode!=TagMode.Capture&&Mode!=TagMode.OrbRush&&Mode!=TagMode.Heist&&Mode!=TagMode.TeamCircuit)return;Players[id].Score+=amount;if(Mode==TagMode.Checkpoint||Mode==TagMode.TeamCircuit)Players[id].Checkpoints++;CheckEnd();
        }
        public bool EliminateOutside(int id)
        {
            if(Finished||(Mode!=TagMode.ZoneSurvival&&Mode!=TagMode.TeamZone)||id<0||id>=Players.Count||Players[id].Eliminated)return false;ResolveZoneEliminations(new[]{id});return true;
        }
        public void ResolveZoneEliminations(int[] ids)
        {
            if(Finished||(Mode!=TagMode.ZoneSurvival&&Mode!=TagMode.TeamZone)||ids==null)return;foreach(int id in ids)if(id>=0&&id<Players.Count)Players[id].Eliminated=true;CheckEnd();
        }
        public bool RespawnPlayer(int id)
        {
            if(Finished||!RespawningMode||id<0||id>=Players.Count)return false;var p=Players[id];if(!p.Eliminated||p.Respawn>0)return false;p.Eliminated=false;p.Protection=protection;return true;
        }
        void CheckEnd()
        {
            if(Mode==TagMode.Infection && Players.All(p=>p.Hunter)) End("Infection complete");
            if(Mode==TagMode.Freeze && Players.Where(p=>!p.Hunter).All(p=>p.Frozen)) End("Hunters froze the whole team");
            if(Mode==TagMode.HotPotato && Players.Count(p=>!p.Eliminated)<=1) End("Last runner standing");
            if(Mode==TagMode.Survival && Players.All(p=>p.Hunter||p.Eliminated)) End("Hunters caught every runner");
            if(Mode==TagMode.TeamFreeze){bool zero=Players.Where(p=>p.Team==0).All(p=>p.Frozen),one=Players.Where(p=>p.Team==1).All(p=>p.Frozen);if(zero||one){WinningTeam=zero&&one?-1:zero?1:0;End(WinningTeam<0?"Freeze draw":"Team "+WinningTeam+" froze the opposition");}}
            if(Mode==TagMode.TeamZone){bool zero=Players.Any(p=>p.Team==0&&!p.Eliminated),one=Players.Any(p=>p.Team==1&&!p.Eliminated);if(!zero||!one){WinningTeam=zero==one?-1:zero?0:1;End(WinningTeam<0?"No team survived":"Team "+WinningTeam+" survived the zone");}}
            if(Mode==TagMode.Knockout&&Players.Count(p=>!p.Eliminated)<=1)End("Knockout complete");
            if(Mode==TagMode.ZoneSurvival&&Players.Count(p=>!p.Eliminated)<=1)End(Players.Any(p=>!p.Eliminated)?"Last runner inside the zone":"No runner survived");
            if(ScoreLimit>0&&!Finished)
            {
                if(TeamMode&&(TeamScore(0)>=ScoreLimit||TeamScore(1)>=ScoreLimit)){End("Team score limit reached");DecideTeam();}
                else if(!TeamMode&&Players.Any(p=>p.Score>=ScoreLimit))End("Score limit reached");
            }
        }
        void End(string outcome){Finished=true;Event=Outcome=outcome;}
        void DecideTeam(){float a=TeamScore(0),b=TeamScore(1);WinningTeam=a==b?-1:a>b?0:1;Outcome=WinningTeam<0?"Teams tied":(WinningTeam==0?"CYAN":"MAGENTA")+" team wins";Event=Outcome;}
        public float TeamScore(int team)=>Players.Where(p=>p.Team==team).Sum(p=>p.Score);
        public bool IsWinner(int id)
        {
            if(!Finished||id<0||id>=Players.Count)return false;var p=Players[id];
            if(Mode==TagMode.ZoneSurvival||Mode==TagMode.Knockout)return !p.Eliminated;
            if(TeamMode)return WinningTeam>=0&&p.Team==WinningTeam;
            if(Mode==TagMode.Freeze||Mode==TagMode.Infection||Mode==TagMode.Survival)
            {bool huntersWon=Mode==TagMode.Freeze?Players.Where(x=>!x.Hunter).All(x=>x.Frozen):Mode==TagMode.Infection?Players.All(x=>x.Hunter):Players.All(x=>x.Hunter||x.Eliminated);return huntersWon?p.Hunter:!p.Hunter&&!p.Frozen&&!p.Eliminated;}
            return Winner.Id==id;
        }
        public RunnerState Winner => Mode==TagMode.HotPotato||Mode==TagMode.Survival||Mode==TagMode.ZoneSurvival||Mode==TagMode.Knockout||Mode==TagMode.TeamZone
            ? Players.OrderBy(p=>p.Eliminated).ThenByDescending(p=>p.Score).First()
            : Players.OrderByDescending(p=>p.Score).First();
    }
}
