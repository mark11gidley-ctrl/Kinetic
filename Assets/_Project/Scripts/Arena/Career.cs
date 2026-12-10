using System;
using System.Collections.Generic;
using System.Linq;
namespace ParkourTag.Arena
{
    public enum Skill { Dash, Shield, Leap, Blink, Pulse, Grapple, Overdrive, Recharge, Stomp, AirBrake, Recall, Cloak, Stasis, Rally, Recovery, Hookshot, Sidestep, RocketBoots, Swap, Magnet, Decoy, Tether, Ward, NovaBurst }
    public enum Perk { Balanced, Sprinter, Acrobat, Engineer, Rescuer, Scavenger, Tank, Airwalker, Slinger, Coolant }
    public enum BotDifficulty { Relaxed, Standard, Expert }
    [Serializable] public sealed class Career
    {
        public int XP,Matches,Wins,Tags,Rescues,Pickups,Abilities; public float BestScore;
        public string LastMatch=""; public int MapsMask,ModesMask;public long MapVisits;
        public int Level=>1+(int)Math.Sqrt(Math.Max(0,XP)/100.0);
        public int NextLevelXP=>Level*Level*100;
        public bool Award(string match,int score,int tags,int rescues,bool won,int map,int mode,int pickups,int abilities)
        {
            if(string.IsNullOrEmpty(match)||match==LastMatch)return false;
            LastMatch=match;Matches++;if(won)Wins++;Tags+=Math.Max(0,tags);Rescues+=Math.Max(0,rescues);Pickups+=Math.Max(0,pickups);Abilities+=Math.Max(0,abilities);
            BestScore=Math.Max(BestScore,score);XP+=50+Math.Max(0,score)/2+Math.Max(0,tags)*10+Math.Max(0,rescues)*15+(won?75:0);
            MapVisits|=(uint)MapsMask;if(map>=0&&map<45)MapVisits|=1L<<map;if(map>=0&&map<31)MapsMask|=1<<map;if(mode>=0&&mode<22)ModesMask|=1<<mode;return true;
        }
        public string[] Achievements=>new[]{Matches>=1?"FIRST CHASE":null,Tags>=25?"TAG MACHINE":null,Rescues>=10?"TEAM HERO":null,Wins>=5?"ON A ROLL":null,Pickups>=30?"SCAVENGER":null,Abilities>=50?"SKILLFUL":null,(MapsMask&255)==255?"EXPLORER":null,(MapsMask&4095)==4095?"GRAND TOUR":null,(MapsMask&1048575)==1048575?"WORLD RUNNER":null,(ModesMask&127)==127?"ALL ROUNDER":null,(ModesMask&2047)==2047?"VERSATILE":null,(MapsMask&268435455)==268435455?"ATLAS RUNNER":null,(ModesMask&16383)==16383?"MODE MASTER":null,Level>=5?"VETERAN":null,((MapVisits|(uint)MapsMask)&FinalCatalog.AuthoredMask)==FinalCatalog.AuthoredMask?"COSMOS RUNNER":null,(ModesMask&4194303)==4194303?"GRANDMASTER MODES":null}.Where(x=>x!=null).ToArray();
    }
    [Serializable] public sealed class ArenaPreferences
    {
        public string Name="M";public int Color=0,Headgear=0,Crosshair=0,SkillChoice=0,PerkChoice=0;
        public bool Trails=true,Minimap=true,Nameplates=true,SpeedFov=true,InvertY=false,ReducedEffects=false,Colorblind=false,VerticalSplit=true;
        public bool ThirdPerson=false,CameraInertia=true,FootIK=true,FootstepAudio=true;public float CameraDistance=3.5f;
        public bool AutoSprint=false; public float Sensitivity=.12f,GamepadSensitivity=150,Fov=92,Volume=.35f;
        public int Quality=1,Fps=120;
        public void Validate()
        {
            CameraDistance=Safe(CameraDistance,1.5f,6,3.5f);PerkChoice=Clamp(PerkChoice,0,9);Name=CleanName(Name);Color=Clamp(Color,0,19);Headgear=Clamp(Headgear,0,11);Crosshair=Clamp(Crosshair,0,3);SkillChoice=Clamp(SkillChoice,0,23);Quality=Clamp(Quality,0,2);Fps=Clamp(Fps,30,240);
            Sensitivity=Safe(Sensitivity,.03f,.35f,.12f);GamepadSensitivity=Safe(GamepadSensitivity,60,300,150);Fov=Safe(Fov,70,110,92);Volume=Safe(Volume,0,1,.35f);
        }
        public static string CleanName(string value)
        {
            var result=new string((value??"").Where(c=>char.IsLetterOrDigit(c)||c==' '||c=='_'||c=='-').Take(18).ToArray()).Trim();return result.Length==0?"Runner":result;
        }
        static int Clamp(int v,int min,int max)=>Math.Max(min,Math.Min(max,v));
        static float Safe(float v,float min,float max,float fallback)=>MatchRules.Finite(v)?Math.Max(min,Math.Min(max,v)):fallback;
    }
}
