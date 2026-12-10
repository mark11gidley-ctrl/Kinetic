using System;
using System.Collections.Generic;
namespace ParkourTag.Arena
{
    public sealed class TrialRun
    {
        public int Gates{get;} public int Laps{get;} public int Passed{get;private set;} public float Elapsed{get;private set;}public int Resets{get;private set;}
        public readonly List<float> Splits=new List<float>();
        public bool Finished=>Passed==Gates*Laps;public int NextGate=>Passed%Gates;public int Lap=>Math.Min(Laps,Passed/Gates+1);
        public TrialRun(int gates,int laps){if(gates<2||gates>64||laps<1||laps>3)throw new ArgumentOutOfRangeException();Gates=gates;Laps=laps;}
        public void Tick(float dt){if(!Finished&&MatchRules.Finite(dt)&&dt>0)Elapsed+=Math.Min(.1f,dt);}
        public bool Pass(int gate){if(Finished||gate!=NextGate)return false;Passed++;Splits.Add(Elapsed);return true;}
        public void Recover(){if(!Finished){Elapsed+=3;Resets++;}}
        public string Medal=>!Finished?"IN PROGRESS":Elapsed<=48*Laps?"GOLD":Elapsed<=65*Laps?"SILVER":Elapsed<=85*Laps?"BRONZE":"FINISHER";
        public static bool Better(float candidate,float previous)=>MatchRules.Finite(candidate)&&candidate>0&&(!MatchRules.Finite(previous)||previous<=0||candidate<previous);
    }
}
