using System;
using System.Collections.Generic;
using System.Linq;
namespace ParkourTag.Arena
{
    [Serializable] public sealed class MapRecipe
    {
        public int Seed=2606,Count=18,Style;
        public void Validate(){Seed=Math.Max(0,Math.Min(999999,Seed));Count=Math.Max(6,Math.Min(25,Count));Style=Math.Max(0,Math.Min(3,Style));}
    }
    [Serializable] public sealed class BlueprintBlock
    {
        public float X,Y,Z,Width,Height,Depth,Pitch;public int Kind;
    }
    public static class BlueprintGenerator
    {
        struct Random32
        {
            uint state;public Random32(int seed){state=unchecked((uint)seed+0x9E3779B9u);}
            public int Next(int maximum){unchecked{state^=state<<13;state^=state>>17;state^=state<<5;}return (int)(state%(uint)maximum);}
        }
        public static BlueprintBlock[] Build(MapRecipe source)
        {
            if(source==null)throw new ArgumentNullException(nameof(source));var r=new MapRecipe{Seed=source.Seed,Count=source.Count,Style=source.Style};r.Validate();
            var random=new Random32(r.Seed);var cells=Enumerable.Range(0,25).ToArray();for(int i=cells.Length-1;i>0;i--){int n=random.Next(i+1);int old=cells[i];cells[i]=cells[n];cells[n]=old;}
            var blocks=new List<BlueprintBlock>();for(int i=0;i<r.Count;i++)
            {
                int kind=r.Style==1?0:r.Style==2?1:r.Style==3?2:random.Next(4);var b=new BlueprintBlock{X=(cells[i]%5-2)*9,Z=(cells[i]/5-2)*9,Kind=kind,Width=6,Depth=5,Height=kind==0?1.2f:kind==1?3.2f:4};
                if(kind==2){b.Width=1.2f;b.Depth=7;}if(kind==3){b.Width=4;b.Depth=8;b.Height=.3f;b.Pitch=random.Next(2)==0?15:-15;b.Y=1;}else b.Y=b.Height*.5f;blocks.Add(b);
            }
            return blocks.ToArray();
        }
    }
    public enum FlagTouch { None,Taken,Returned }
    public sealed class CaptureFlags
    {
        public readonly int[] Carrier={-1,-1};public readonly bool[] Dropped={false,false};public readonly float[] ReturnIn={0,0};
        public FlagTouch Touch(int player,int team,int flag)
        {
            if(player<0||player>11||team<0||team>1||flag<0||flag>1)return FlagTouch.None;
            if(team==flag){if(Dropped[flag]){Home(flag);return FlagTouch.Returned;}return FlagTouch.None;}
            if(Carrier[flag]>=0)return FlagTouch.None;Carrier[flag]=player;Dropped[flag]=false;ReturnIn[flag]=0;return FlagTouch.Taken;
        }
        public int Drop(int player)
        {
            if(player<0)return -1;for(int i=0;i<2;i++)if(Carrier[i]==player){Carrier[i]=-1;Dropped[i]=true;ReturnIn[i]=15;return i;}return -1;
        }
        public bool Capture(int player,int team)
        {
            if(player<0||team<0||team>1)return false;int enemy=1-team;if(Carrier[enemy]!=player||Carrier[team]>=0||Dropped[team])return false;Home(enemy);return true;
        }
        public void Tick(float dt){if(!MatchRules.Finite(dt)||dt<=0)return;for(int i=0;i<2;i++)if(Dropped[i]){ReturnIn[i]=Math.Max(0,ReturnIn[i]-dt);if(ReturnIn[i]<=0)Home(i);}}
        void Home(int flag){Carrier[flag]=-1;Dropped[flag]=false;ReturnIn[flag]=0;}
    }
    public sealed class PartyVote
    {
        public readonly int[] Candidates;readonly Dictionary<int,int> ballots=new Dictionary<int,int>();
        public PartyVote(int[] candidates){if(candidates==null||candidates.Length!=3||candidates.Any(x=>x<0))throw new ArgumentException("Three valid candidates required.");Candidates=(int[])candidates.Clone();}
        public bool Cast(int player,int option){if(player<0||player>11||option<0||option>2)return false;ballots[player]=option;return true;}
        public int[] Counts=>Enumerable.Range(0,3).Select(i=>ballots.Values.Count(v=>v==i)).ToArray();
        public int WinningMap {get{var c=Counts;int best=0;for(int i=1;i<3;i++)if(c[i]>c[best])best=i;return Candidates[best];}}
        public void Remove(int player)=>ballots.Remove(player);
    }
    public sealed class PartySeries
    {
        public int Rounds{get;private set;}public readonly int[] Wins=new int[12];readonly HashSet<string> recorded=new HashSet<string>();
        public bool Record(string match,bool[] winners)
        {
            if(string.IsNullOrEmpty(match)||recorded.Contains(match)||winners==null||winners.Length>12||winners.Length<2)return false;recorded.Add(match);Rounds++;for(int i=0;i<winners.Length;i++)if(winners[i])Wins[i]++;return true;
        }
        public void Reset(){Rounds=0;recorded.Clear();Array.Clear(Wins,0,Wins.Length);}
    }
    public static class ShrinkingZone
    {
        public static float Radius(float elapsed,float duration){if(!MatchRules.Finite(elapsed)||!MatchRules.Finite(duration)||duration<=0)return 52;return 52-44*Math.Max(0,Math.Min(1,elapsed/duration));}
        public static float Exposure(float current,bool outside,float dt){if(!MatchRules.Finite(current))current=0;if(!MatchRules.Finite(dt)||dt<=0)return current;return Math.Max(0,Math.Min(4,current+(outside?1:-2)*Math.Min(dt,.1f)));}
    }
}
