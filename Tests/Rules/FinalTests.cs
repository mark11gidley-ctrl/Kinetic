using System;
using System.Linq;
using ParkourTag.Arena;
static class FinalTests
{
    static int count;static void Check(bool ok,string label){count++;if(!ok)throw new Exception("FINALE: "+label);}
    static MatchRules Match(TagMode mode,float limit=0){var m=new MatchRules();m.Begin(new[]{"M","A","B","C"},mode,120,2,10,limit);m.Tick(2);return m;}
    public static void Run()
    {
        Check(Enum.GetValues(typeof(Skill)).Length==24&&FinalCatalog.DefaultCooldowns().Length==24,"24 skill definitions and cooldowns");
        Check(FinalCatalog.DefaultCooldowns().All(x=>x>=1&&x<=60),"bounded cooldowns");Check(Enum.GetValues(typeof(Perk)).Length==10,"ten perks");
        Check(Enum.GetValues(typeof(TagMode)).Length==22,"22 mode IDs");Check(FinalCatalog.NextAuthored(27,1)==29&&FinalCatalog.NextAuthored(44,1)==0,"vote rotation skips workshop");
        var career=new Career{MapsMask=268435455};career.Award("migrate",0,0,0,false,44,21,0,0);Check((career.MapVisits&(1L<<44))!=0&&(career.MapVisits&268435455)==268435455,"64 bit map migration keeps legacy visits");
        for(int i=0;i<45;i++)if(i!=28)career.Award("final"+i,0,0,0,false,i,i%22,0,0);
        Check(career.Achievements.Contains("COSMOS RUNNER")&&career.Achievements.Contains("GRANDMASTER MODES")&&career.Achievements.Contains("ATLAS RUNNER"),"final and old achievement milestones");
        Check((career.MapVisits&(1L<<28))==0,"workshop not required for authored-map milestone");
        var p=new ArenaPreferences{SkillChoice=999,Headgear=999,Color=999,PerkChoice=999};p.Validate();Check(p.SkillChoice==23&&p.Headgear==11&&p.Color==19&&p.PerkChoice==9,"expanded loadout bounds");
        var m=Match(TagMode.TeamFreeze);Check(m.TeamMode&&!m.Tag(0,2),"team freeze friendly tags blocked");Check(m.Tag(0,1)&&m.Players[1].Frozen&&!m.Finished,"team freeze freezes opponent");Check(!m.Rescue(0,1,1,1),"enemy cannot thaw opponent");Check(m.Rescue(3,1,.75f,.75f)&&m.Players[3].Rescues==1,"team freeze friendly rescue");
        m.Tick(2);m.Tag(0,1);m.Tag(2,3);Check(m.Finished&&m.WinningTeam==0&&m.IsWinner(2),"team freeze victory");
        m=Match(TagMode.TeamCrown);Check(m.Players[0].Score==4&&m.Players[1].Score==0,"team crown possession points");Check(!m.CanTag(2,0)&&m.CanTag(1,0),"team crown can only steal enemy holder");m.Tag(1,0);m.Tick(2);Check(m.Players[1].Hunter&&m.TeamScore(1)==4,"team crown transfer");m.Tick(200);Check(m.WinningTeam>=-1&&m.Finished,"team crown timeout outcome");
        m=Match(TagMode.Heist,25);Check(m.TeamMode&&m.RespawningMode,"heist policy");m.Players[1].Orbs=5;Check(m.Tag(0,1)&&m.Players[1].Orbs==0&&m.Players[1].Eliminated,"heist tags spill and respawn");m.AddObjective(0,25);Check(m.Finished&&m.WinningTeam==0,"heist deposits score for team");
        m=Match(TagMode.Overclock);m.Tick(18);Check(m.Players[1].Hunter&&m.Players.Count(x=>x.Hunter)==1,"scheduled hunter rotation");m.Tick(20);Check(m.Players[2].Hunter,"repeated rotation");m.Tick(2);Check(m.Tag(2,3)&&m.Players[3].Hunter,"contact can pass rotating role");
        m=Match(TagMode.Vampire);m.Players[1].Score=30;float score=m.Players[0].Score;Check(m.Tag(0,1)&&m.Players[1].Score==20&&m.Players[0].Score==score+12,"vampire score transfer");Check(!m.Tag(1,0),"vampire mutual grace");
        m=Match(TagMode.Knockout);m.Tag(0,1);m.Tag(0,2);m.Tag(0,3);Check(m.Finished&&m.IsWinner(0)&&!m.IsWinner(1),"knockout last runner");
        m=Match(TagMode.TeamCircuit,20);Check(!m.CanTag(0,1),"circuit has no contact tags");m.AddObjective(0,10);m.AddObjective(2,10);Check(m.Players[0].Checkpoints==1&&m.Players[2].Checkpoints==1&&m.WinningTeam==0,"team circuit shared scoring");
        m=Match(TagMode.TeamZone);Check(!m.Tag(0,2),"team zone friendly tags blocked");m.ResolveZoneEliminations(new[]{0,2});Check(m.Finished&&m.WinningTeam==1&&m.IsWinner(3),"zone team victory");
        m=Match(TagMode.TeamZone);m.ResolveZoneEliminations(new[]{0,1,2,3});Check(m.Finished&&m.WinningTeam==-1&&!m.IsWinner(0),"zone team simultaneous draw");
        foreach(TagMode mode in Enum.GetValues(typeof(TagMode)))
        {
            m=Match(mode);for(int i=0;i<120;i++){m.Tick(.02f);foreach(var actor in m.Players)Check(float.IsFinite(actor.Score)&&actor.Score>=0&&actor.Protection>=0,"mode invariants "+mode);}m.Tick(200);Check(m.Finished,"mode timeout "+mode);
        }
        Console.WriteLine("PASS: "+count+" Finale rule, loadout, migration and simulation assertions.");
    }
}
