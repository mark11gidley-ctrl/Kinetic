using System;
using ParkourTag.Arena;
class Program
{
    static int checks;
    static void Check(bool pass,string name){checks++;if(!pass)throw new Exception("FAIL: "+name);}
    static MatchRules Match(TagMode mode){var m=new MatchRules();m.Begin(new[]{"M","Bot 1","Bot 2"},mode,120,2,10);return m;}
    static void Main()
    {
        var m=Match(TagMode.Classic);
        Check(!m.Tag(0,1),"spawn protection");m.Tick(2);
        Check(!m.Tag(1,2),"runners cannot tag");Check(!m.Tag(-1,2),"invalid ids rejected");Check(!m.Tag(0,0),"self-tag rejected");
        Check(m.Tag(0,1),"hunter tags runner");Check(!m.Players[0].Hunter&&m.Players[1].Hunter,"role transfer");
        Check(!m.Tag(1,0),"no instant tag back");Check(m.Players[0].Tags==1,"tag credit");m.Tick(2);Check(m.Tag(1,2),"tag after immunity expires");
        m.Tick(200);Check(m.Finished&&m.Remaining==0,"time limit");Check(!m.Tag(2,0),"finished match immutable");
        m=Match(TagMode.Infection);m.Tick(2);Check(m.Tag(0,1),"infection spreads");Check(m.Players[0].Hunter&&m.Players[1].Hunter,"infected remain infected");
        Check(m.Tag(0,2)&&m.Finished,"all infected ends round");
        m=Match(TagMode.Freeze);m.Tick(2);Check(m.Tag(0,1)&&m.Players[1].Frozen,"freeze target");
        Check(!m.Rescue(0,1,2,1.5f),"hunters cannot rescue");Check(!m.Rescue(2,1,.7f,1.5f),"rescue requires sustained proximity");
        Check(m.Rescue(2,1,.8f,1.5f)&&!m.Players[1].Frozen,"teammate rescue");Check(m.Players[2].Rescues==1,"rescue credit");Check(!m.Tag(0,1),"rescue grants protection");
        m.Tick(2);m.Tag(0,1);m.Tag(0,2);Check(m.Finished,"all runners frozen ends round");
        m=Match(TagMode.HotPotato);m.Tick(2);m.Tag(0,1);Check(m.Fuse==8,"passing preserves fuse");m.Tick(8);
        Check(m.Players[1].Eliminated&&!m.Finished,"charge eliminates current carrier");Check(m.Players[0].Hunter,"charge reassigned");
        m.Tick(10);Check(m.Finished&&m.Winner.Id==2,"last surviving runner wins");
        m=Match(TagMode.Classic);m.Tick(-1);Check(m.Remaining==120,"negative delta ignored");
        m.Tick(float.NaN);Check(m.Remaining==120,"NaN delta rejected");m.Tick(float.PositiveInfinity);Check(m.Remaining==120,"infinite delta rejected");
        Check(!m.Rescue(-1,99,1,1),"invalid rescue indices rejected");
        m=Match(TagMode.Crown);m.Tick(2);Check(m.Players[0].Score==4&&m.Players[1].Score==0,"only crown holder scores");
        Check(!m.Tag(0,1),"crown holder cannot tag pursuers");Check(m.Tag(1,0),"pursuer steals crown");Check(m.Players[1].Hunter&&!m.Players[0].Hunter,"crown transfers");
        m.Tick(2);Check(m.Players[1].Score==4,"new holder scores");Check(!m.Tag(0,2),"non-holder cannot be robbed");
        m=Match(TagMode.TeamTag);m.Tick(2);Check(!m.Tag(0,2),"friendly tags blocked");Check(m.Tag(0,1),"enemy tags score");
        Check(m.TeamScore(0)==10&&m.TeamScore(1)==0,"team score aggregation");Check(!m.Tag(1,0),"mutual contact grace");m.Tick(120);Check(m.Finished&&m.WinningTeam==0,"team time limit winner");Check(m.IsWinner(0)&&m.IsWinner(2)&&!m.IsWinner(1),"whole winning team credited");
        m=Match(TagMode.TeamTag);m.Tick(120);Check(m.WinningTeam==-1&&!m.IsWinner(0),"team ties produce no false win");
        m=Match(TagMode.Survival);m.Tick(2);Check(m.Tag(0,1)&&m.Players[1].Eliminated,"survival tag eliminates");Check(!m.Tag(1,2),"eliminated runner cannot tag");Check(m.Tag(0,2)&&m.Finished,"hunter catches all runners");Check(m.IsWinner(0)&&!m.IsWinner(1),"hunter win credited");
        m=Match(TagMode.Survival);m.Tick(120);Check(!m.IsWinner(0)&&m.IsWinner(1)&&m.IsWinner(2),"surviving runners win timeout");
        m=new MatchRules();m.Begin(new[]{"A","B","C","D"},TagMode.TeamTag,120,2,10,10);m.Tick(2);m.Tag(0,1);Check(m.Finished&&m.WinningTeam==0,"team score limit");
        m=new MatchRules();m.Begin(new[]{"A","B"},TagMode.Crown,120,2,10,5);m.Tick(3);Check(m.Finished&&m.Winner.Id==0,"crown score limit");
        m=new MatchRules();m.Begin(new[]{"A","B","C"},TagMode.Classic,120,2,10,0,2);Check(m.Players[2].Hunter,"starting hunter rotates");
        m=Match(TagMode.Infection);m.Tick(2);m.Tag(0,1);m.Tag(0,2);Check(m.Players[0].Score==22&&m.Players[0].BestStreak==2,"streak bonus scoring");
        m=Match(TagMode.Infection);m.Combos=false;m.Tick(2);m.Tag(0,1);m.Tag(0,2);Check(m.Players[0].Score==20,"streak modifier disabled");
        var p=new ArenaPreferences{Name="<b> M !!!",Color=99,Headgear=-2,SkillChoice=99,Sensitivity=float.NaN,Fov=200,Volume=-1};p.Validate();
        Check(p.Name=="b M"&&p.Color==19&&p.Headgear==0&&p.SkillChoice==23,"profile values sanitized");Check(p.Sensitivity==.12f&&p.Fov==110&&p.Volume==0,"invalid preferences repaired");Check(ArenaPreferences.CleanName("!@#$")=="Runner","empty name fallback");
        var c=new Career();Check(c.Level==1&&c.NextLevelXP==100,"initial XP thresholds");
        Check(c.Award("one",100,2,1,true,0,0,3,1),"career awards match");int xp=c.XP;Check(!c.Award("one",100,2,1,true,0,0,3,1)&&c.XP==xp,"duplicate award prevented");Check(c.Wins==1&&c.Tags==2&&c.Rescues==1&&c.Matches==1,"career totals");Check(Array.IndexOf(c.Achievements,"FIRST CHASE")>=0,"first achievement");
        for(int i=1;i<8;i++)c.Award("match"+i,100,4,2,true,i,i%7,5,8);
        Check(Array.IndexOf(c.Achievements,"EXPLORER")>=0&&Array.IndexOf(c.Achievements,"ALL ROUNDER")>=0,"map and mode exploration achievements");
        Check(c.XP>=100&&c.Level>=2&&c.NextLevelXP>c.XP,"XP level thresholds");
        bool invalid=false;try{m.Begin(new[]{"a","b"},TagMode.Classic,float.NaN,2,10);}catch(ArgumentException){invalid=true;}Check(invalid,"invalid match settings rejected");
        ContactTests.Run();ExpansionTests.Run();AscensionTests.Run();FinalTests.Run();
        Console.WriteLine("PASS: "+checks+" checks across seven modes, progression and preferences.");
    }
}
