using System;
using System.Linq;
using ParkourTag.Arena;
static class AscensionTests
{
    static int count;static void Check(bool ok,string label){count++;if(!ok)throw new Exception("ASCENSION: "+label);}
    static MatchRules Match(TagMode mode,float limit=0){var m=new MatchRules();m.Begin(new[]{"M","A","B","C"},mode,120,2,10,limit);m.Tick(2);return m;}
    public static void Run()
    {
        var a=BlueprintGenerator.Build(new MapRecipe{Seed=10,Count=25});var b=BlueprintGenerator.Build(new MapRecipe{Seed=10,Count=25});
        Check(a.Length==25&&b.Length==25,"layout count");for(int i=0;i<a.Length;i++)Check(a[i].X==b[i].X&&a[i].Z==b[i].Z&&a[i].Kind==b[i].Kind&&a[i].Pitch==b[i].Pitch,"deterministic layout "+i);
        var c=BlueprintGenerator.Build(new MapRecipe{Seed=11,Count=25});Check(a.Where((block,i)=>block.Kind!=c[i].Kind||block.X!=c[i].X).Any(),"seed changes layout");
        for(int seed=0;seed<100;seed++)
        {
            var blocks=BlueprintGenerator.Build(new MapRecipe{Seed=seed,Count=25});Check(blocks.Select(x=>(x.X,x.Z)).Distinct().Count()==25,"unique cells");
            foreach(var block in blocks)Check(Math.Abs(block.X)+block.Width/2<26&&Math.Abs(block.Z)+block.Depth/2<26&&block.Width>0&&block.Height>0&&block.Depth>0,"perimeter clearance");
        }
        var recipe=new MapRecipe{Seed=-1,Count=999,Style=99};recipe.Validate();Check(recipe.Seed==0&&recipe.Count==25&&recipe.Style==3,"recipe bounds");
        foreach(int style in new[]{1,2,3})Check(BlueprintGenerator.Build(new MapRecipe{Style=style}).All(x=>x.Kind==style-1),"style profile "+style);
        var flags=new CaptureFlags();Check(flags.Touch(0,0,0)==FlagTouch.None,"cannot take own home flag");Check(flags.Touch(0,0,1)==FlagTouch.Taken,"take enemy flag");Check(flags.Touch(2,0,1)==FlagTouch.None,"no duplicate carrier");Check(flags.Capture(0,0)&&flags.Carrier[1]==-1,"capture with own flag home");
        flags.Touch(0,0,1);flags.Touch(1,1,0);Check(!flags.Capture(0,0),"own flag away blocks capture");Check(flags.Drop(1)==0&&flags.Dropped[0],"carrier drops flag");Check(!flags.Capture(0,0),"own dropped flag blocks capture");Check(flags.Touch(2,0,0)==FlagTouch.Returned&&!flags.Dropped[0],"friendly return");Check(flags.Capture(0,0),"capture after return");
        flags.Touch(0,0,1);flags.Drop(0);flags.Tick(14);Check(flags.Dropped[1]&&flags.ReturnIn[1]==1,"return countdown");flags.Tick(1);Check(!flags.Dropped[1]&&flags.Carrier[1]==-1,"automatic return");Check(flags.Drop(-1)==-1&&flags.Touch(99,0,1)==FlagTouch.None,"invalid flag input");
        var match=Match(TagMode.Capture,50);Check(match.TeamMode&&match.RespawningMode,"capture team respawn policy");Check(!match.Tag(0,2),"capture friendly tags blocked");Check(match.Tag(0,1)&&match.Players[1].Eliminated&&match.Players[0].Score==2,"capture tag points and respawn");match.AddObjective(0,50);Check(match.Finished&&match.WinningTeam==0&&match.IsWinner(2),"capture whole team wins");
        match=Match(TagMode.OrbRush);match.Players[1].Orbs=5;Check(match.Tag(0,1)&&match.Players[1].Orbs==0&&match.Players[0].Score==0,"orb loss on tag without score farming");match.AddObjective(0,25);Check(match.Players[0].Score==25,"bank scoring");
        match=Match(TagMode.ZoneSurvival);Check(!match.CanTag(0,1),"zone disables tags");match.ResolveZoneEliminations(new[]{0,1,2});Check(match.Finished&&match.IsWinner(3),"last safe runner wins");
        match=Match(TagMode.ZoneSurvival);match.ResolveZoneEliminations(new[]{0,1,2,3});Check(match.Finished&&match.Players.All(p=>!match.IsWinner(p.Id)),"simultaneous elimination has no false winner");
        Check(ShrinkingZone.Radius(0,120)==52&&ShrinkingZone.Radius(120,120)==8,"zone bounds");Check(ShrinkingZone.Radius(-100,120)==52&&ShrinkingZone.Radius(300,120)==8,"zone clamped clock");Check(ShrinkingZone.Radius(float.NaN,0)==52,"invalid zone input");
        float exposure=0;for(int i=0;i<50;i++)exposure=ShrinkingZone.Exposure(exposure,true,.1f);Check(exposure==4,"outside exposure capped");for(int i=0;i<10;i++)exposure=ShrinkingZone.Exposure(exposure,false,.1f);Check(Math.Abs(exposure-2)<.001f,"inside repairs twice as fast");
        var vote=new PartyVote(new[]{4,8,28});Check(vote.WinningMap==4,"empty vote deterministic default");Check(vote.Cast(0,1)&&vote.WinningMap==8,"vote accepted");vote.Cast(0,2);Check(vote.Counts[1]==0&&vote.Counts[2]==1,"one ballot per player");vote.Cast(1,0);Check(vote.WinningMap==4,"deterministic tie");vote.Remove(1);Check(vote.WinningMap==28,"disconnect removes vote");Check(!vote.Cast(12,1)&&!vote.Cast(0,9),"invalid vote rejected");
        var series=new PartySeries();Check(series.Record("a",new[]{true,false,true})&&series.Rounds==1&&series.Wins[0]==1&&series.Wins[2]==1,"team round winners");Check(!series.Record("a",new[]{true,false,true})&&series.Rounds==1,"duplicate round ignored");series.Record("b",new[]{false,true,false});Check(series.Rounds==2&&series.Wins[1]==1,"next round standings");Check(!series.Record("a",new[]{true,false,true}),"older duplicate round ignored");series.Reset();Check(series.Rounds==0&&series.Wins.All(x=>x==0),"series reset");
        var career=new Career();for(int i=0;i<29;i++)career.Award("atlas"+i,0,0,0,false,i,i%14,0,0);Check(career.Achievements.Contains("ATLAS RUNNER")&&career.Achievements.Contains("MODE MASTER")&&career.Achievements.Contains("EXPLORER"),"new and old career milestones");
        Console.WriteLine("PASS: "+count+" Ascension checks including 100 generated map recipes.");
    }
}
