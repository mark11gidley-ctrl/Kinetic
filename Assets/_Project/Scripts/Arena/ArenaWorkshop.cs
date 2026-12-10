using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        void WorkshopMenu()
        {
            Heading("MAP WORKSHOP / RECIPE LAB");GUILayout.Label("Create deterministic obstacle layouts, preview the floor plan and save three local recipes. Recipes synchronize with hosted games through shared settings.",label);GUI.enabled=net==null;
            GUILayout.Label("Layout seed (0-999999)",small);string seedInput=GUILayout.TextField(Settings.MapSeed.ToString(),6,GUILayout.Height(30));if(int.TryParse(seedInput,out int seedValue))Settings.MapSeed=Mathf.Clamp(seedValue,0,999999);Settings.MapDensity=Mathf.RoundToInt(Slider("Obstacle count",Settings.MapDensity,6,25,"0"));
            if(Button("STYLE: "+new[]{"MIXED","VAULTS","ROOF BLOCKS","WALL LANES"}[Settings.MapStyle]))Settings.MapStyle=(Settings.MapStyle+1)%4;
            GUILayout.BeginHorizontal();var styles=new[]{"STARTER MIX","VAULT RUN","ROOF RUN","WALL MAZE"};for(int i=0;i<4;i++)if(Button(styles[i])){Settings.MapSeed=2606+i*137;Settings.MapDensity=12+i*4;Settings.MapStyle=i;}GUILayout.EndHorizontal();
            var recipe=new MapRecipe{Seed=Settings.MapSeed,Count=Settings.MapDensity,Style=Settings.MapStyle};
            var rect=GUILayoutUtility.GetRect(350,260,GUILayout.ExpandWidth(false));GUI.color=new Color(.06f,.1f,.15f);GUI.DrawTexture(rect,Texture2D.whiteTexture);foreach(var b in BlueprintGenerator.Build(recipe)){GUI.color=b.Kind==3?Color.yellow:Color.cyan;GUI.DrawTexture(new Rect(rect.center.x+b.X*4-b.Width*2,rect.center.y-b.Z*4-b.Depth*2,b.Width*4,b.Depth*4),Texture2D.whiteTexture);}GUI.color=Color.white;
            GUILayout.BeginHorizontal();for(int i=0;i<3;i++){if(Button("SAVE "+(i+1))){PlayerPrefs.SetString("arena.recipe.v6."+i,JsonUtility.ToJson(recipe));PlayerPrefs.Save();status="Recipe saved.";}if(Button("LOAD "+(i+1))){if(!PlayerPrefs.HasKey("arena.recipe.v6."+i)){status="This recipe slot is empty.";continue;}try{var r=JsonUtility.FromJson<MapRecipe>(PlayerPrefs.GetString("arena.recipe.v6."+i,"{}"));if(r!=null){r.Validate();Settings.MapSeed=r.Seed;Settings.MapDensity=r.Count;Settings.MapStyle=r.Style;}}catch(System.ArgumentException){status="Recipe could not be read.";}}}GUILayout.EndHorizontal();
            if(Button("BUILD & PLAY THIS LAYOUT")){MapChoice=ArenaMap.Workshop;ClearRunners();BuildMap();Lobby();menuTab=0;}
            if(Button("COPY RECIPE JSON")){GUIUtility.systemCopyBuffer=JsonUtility.ToJson(recipe);status="Recipe JSON copied.";}GUI.enabled=true;
            if(net!=null)GUILayout.Label("Disconnect before editing a recipe. The host's recipe is authoritative in multiplayer.",small);
        }
        void NewTraversal(ArenaRunner a,ref ParkourTag.Core.MovementInput input,float dt)
        {
            ref var state=ref a.Character.Motor.State;
            if(Settings.Traversal&&Settings.GravityBubbles&&!state.Grounded)
                foreach(var p in Map.GravityZones)if(Vector3.Distance(state.Position,p)<4){state.Velocity.y+=a.Character.Settings.Air.Gravity*.65f*dt;break;}
            if(a.InteractBuffered)
            {
                if(a.ZipUntil>Time.time)a.ZipUntil=0;
                else if(Settings.Traversal&&Settings.Ziplines&&a.ZipReady<=Time.time)
                    for(int i=0;i<Map.ZipStarts.Count;i++)if(Vector3.Distance(state.Position,Map.ZipStarts[i])<2.6f){a.ZipTarget=Map.ZipEnds[i];a.ZipUntil=Time.time+4;a.ZipReady=Time.time+1;break;}
            }
            a.InteractBuffered=false;
            if(a.ZipUntil>Time.time)
            {
                var direction=a.ZipTarget-state.Position;if(direction.magnitude<1.5f)a.ZipUntil=0;else a.Character.Motor.Launch(direction.normalized*18,.12f,input);
            }
        }
    }
}
