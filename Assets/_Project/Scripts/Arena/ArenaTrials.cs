using System;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        bool trialActive;TrialRun trial;int trialLaps=1,trialBots,trialLocals;TagMode trialMode;
        ArenaSettings trialSettings;float trialBest;float[] trialOldSplits=new float[0];Vector3 trialLast;
        [Serializable] sealed class TrialRecord {public float Seconds;public float[] Splits;}
        string TrialKey=>"arena.trial.finale."+(int)MapChoice+"."+trialLaps;
        static string TrialTime(float t)=>TimeSpan.FromSeconds(Math.Max(0,t)).ToString(@"mm\:ss\.ff");
        TrialRecord ReadTrial()
        {
            try{var r=JsonUtility.FromJson<TrialRecord>(PlayerPrefs.GetString(TrialKey,"{}"));if(r==null||!MatchRules.Finite(r.Seconds)||r.Seconds<=0||r.Splits==null||r.Splits.Length!=8*trialLaps)return new TrialRecord();float last=0;foreach(float split in r.Splits){if(!MatchRules.Finite(split)||split<last||split>r.Seconds)return new TrialRecord();last=split;}return r;}
            catch(ArgumentException){return new TrialRecord();}
        }
        void TrialMenu()
        {
            Heading("VELOCITY TIME TRIALS");GUILayout.Label("Solo ordered-gate perimeter circuits. 44 arenas + workshop / 1-3 laps / local PBs / splits / medals. R restarts. Esc pauses or recovers to the previous checkpoint (+3 seconds).",label);
            GUI.enabled=net==null;
            if(Button("ARENA: "+ArenaMaps.Titles[(int)MapChoice])){MapChoice=(ArenaMap)(((int)MapChoice+1)%ArenaMaps.Titles.Length);ClearRunners();BuildMap();Lobby();}
            if(Button("LAPS: "+trialLaps))trialLaps=trialLaps%3+1;
            var record=ReadTrial();GUILayout.Label(record.Seconds>0?"BEST: "+TrialTime(record.Seconds):"NO RECORD YET",title);
            GUILayout.Label("Gold "+48*trialLaps+"s / Silver "+65*trialLaps+"s / Bronze "+85*trialLaps+"s. Provisional targets. Standard speed, gravity, stamina, double jump and slide boost. Skills, pickups, portals and new match modifiers are disabled to keep records comparable. No XP awards.",label);
            if(Button("RUN COURSE"))StartTrial();GUI.enabled=true;
        }
        void StartTrial()
        {
            if(net!=null)return;trialBots=botCount;trialLocals=localCount;trialMode=Mode;trialSettings=Instantiate(Settings);botCount=0;localCount=1;Lobby();trialActive=true;Mode=TagMode.Classic;Rules.Mode=Mode;Settings.Perks=false;Runners[0].PerkChoice=Perk.Balanced;
            Settings.SpeedMultiplier=Settings.GravityMultiplier=1;Settings.MaxStamina=100;Settings.SprintDrain=14;Settings.StaminaRegen=20;Settings.DoubleJumpCost=18;Settings.SlideBoostImpulse=3;
            Settings.Stamina=Settings.DoubleJump=Settings.SlideBoost=true;Settings.Abilities=Settings.Pickups=Settings.Traversal=Settings.Momentum=Settings.AirDash=Settings.EnergyPads=Settings.SpeedLanes=false;Settings.Practice=true;
            Rules.Players.Add(new RunnerState{Id=0,Name=Prefs.Name});RestartTrial();
        }
        void RestartTrial()
        {
            trial=new TrialRun(8,trialLaps);var record=ReadTrial();trialBest=record.Seconds;trialOldSplits=record.Splits??new float[0];
            var a=Runners[0];a.Character.Settings.Air.Gravity=Movement.Air.Gravity;a.Character.Configure(a.Character.Settings,Simulation,a);a.Character.SimulateLocally=false;a.Character.Teleport(Course[7]+Vector3.up*.15f,0);a.Yaw=a.Pitch=0;a.Energy=100;a.Momentum=0;a.UsedAirJump=a.AirDashUsed=false;a.DashReady=a.ShieldUntil=a.SpeedUntil=a.GrappleUntil=a.TraversalReady=a.SlideReady=0;trialLast=a.transform.position;
            Rules.Finished=false;Rules.Elapsed=0;Rules.Event="Follow the checkpoints in order";running=true;paused=false;recorded=false;countdown=3;Lock(true);
        }
        void RecoverTrial()
        {
            if(!trialActive||trial.Finished)return;trial.Recover();var p=Course[(trial.NextGate+7)%8]+Vector3.up*.15f;Runners[0].Character.Teleport(p,Runners[0].Yaw);trialLast=p;
        }
        void TickTrial()
        {
            if(trial.Finished)return;var a=Runners[0];var position=a.transform.position;var goal=Course[trial.NextGate]+Vector3.up;var segment=position-trialLast;float t=segment.sqrMagnitude<.0001f?0:Mathf.Clamp01(Vector3.Dot(goal-trialLast,segment)/segment.sqrMagnitude);
            if(Vector3.Distance(goal,trialLast+segment*t)<2.8f&&trial.Pass(trial.NextGate))
            {
                Tone(1100,.08f);if(trial.Finished){Rules.Finished=true;Rules.Outcome=trial.Medal+" / "+TrialTime(trial.Elapsed);if(TrialRun.Better(trial.Elapsed,trialBest)){PlayerPrefs.SetString(TrialKey,JsonUtility.ToJson(new TrialRecord{Seconds=trial.Elapsed,Splits=trial.Splits.ToArray()}));PlayerPrefs.Save();}}
            }
            trialLast=position;Rules.Elapsed=trial.Elapsed;
        }
        void EndTrial()
        {
            if(!trialActive)return;trialActive=false;if(trialSettings){JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(trialSettings),Settings);Destroy(trialSettings);}botCount=trialBots;localCount=trialLocals;Mode=trialMode;
        }
        void TrialHud(float width,float height)
        {
            GUI.Box(new Rect(20,20,390,115),GUIContent.none,card);GUI.Label(new Rect(40,30,350,28),"LAP "+trial.Lap+" / "+trialLaps+" | GATE "+(trial.NextGate+1)+" / 8",label);GUI.Label(new Rect(40,65,350,50),TrialTime(trial.Elapsed),title);
            if(trial.Passed>0&&trial.Passed<=trialOldSplits.Length)GUI.Label(new Rect(40,180,350,30),"PB DELTA "+(trial.Splits[trial.Passed-1]-trialOldSplits[trial.Passed-1]).ToString("+0.00;-0.00;0.00")+"s",label);
            var rect=new Rect(0,0,width,height);DrawCrosshair(rect);DrawTelemetry(rect,Runners[0],Rules.Players[0]);
            for(int i=0;i<Course.Length;i++){var p=Runners[0].View.WorldToViewportPoint(Course[i]+Vector3.up*3.8f);if(p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1)GUI.Label(new Rect(p.x*width-10,(1-p.y)*height,45,25),(i+1).ToString(),small);}
            if(countdown>0)GUI.Label(new Rect(width/2-150,height/2-80,300,150),Mathf.CeilToInt(countdown).ToString(),big);
        }
        void TrialResults()
        {
            Heading(Rules.Outcome);GUILayout.Label(TrialRun.Better(trial.Elapsed,trialBest)?"NEW PERSONAL BEST":"PREVIOUS BEST "+TrialTime(trialBest),title);GUILayout.Label(trial.Resets+" recoveries / no career XP",small);
            scroll=GUILayout.BeginScrollView(scroll);for(int i=0;i<trial.Splits.Count;i++)GUILayout.Label("Lap "+(i/8+1)+" / Gate "+(i%8+1)+" / "+TrialTime(trial.Splits[i])+(i<trialOldSplits.Length?" / delta "+(trial.Splits[i]-trialOldSplits[i]).ToString("+0.00;-0.00;0.00"):""),small);GUILayout.EndScrollView();if(Button("RETRY"))RestartTrial();if(Button("RETURN TO LOBBY"))Disconnect();
        }
    }
}
