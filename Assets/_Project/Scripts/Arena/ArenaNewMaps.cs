using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaMaps
    {
        void BuildNewMap(ArenaMap map)
        {
            switch(map)
            {
                case ArenaMap.Foundry:
                    foreach(int side in new[]{-1,1}){for(int i=-1;i<=1;i++){var p=new Vector3(side*17,0,i*17);Box("Furnace",p+Vector3.up*2,new Vector3(7,4,7),wall);Box("Heat vent",p+new Vector3(-side*3.55f,2,0),new Vector3(.1f,2,4),accent);Cylinder("Stack",p+Vector3.up*5,new Vector3(2,1.2f,2),dark);}Box("Pipe vault",new Vector3(side*8,.65f,0),new Vector3(3,1.3f,18),dark);}
                    Crossing(3);break;
                case ArenaMap.Garden:
                    foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){var p=new Vector3(x*18,0,z*18);Box("Terrace",p+Vector3.up*.5f,new Vector3(9,1,9),wall);Box("Planter",p+new Vector3(x*2,1.5f,0),new Vector3(2,2,6),foliage);for(int i=-1;i<=1;i++)Cylinder("Bamboo",p+new Vector3(-x*2,2,i*1.5f),new Vector3(.25f,2,.25f),foliage);}
                    Box("Pavilion deck",Vector3.up*.7f,new Vector3(10,1.4f,10),wall);foreach(int x in new[]{-4,4})foreach(int z in new[]{-4,4})Box("Pavilion pillar",new Vector3(x,3,z),new Vector3(.6f,4,.6f),dark);Box("Pavilion roof",Vector3.up*5.2f,new Vector3(12,.5f,12),accent);Ramp(new Vector3(0,.7f,-7),new Vector3(5,.35f,6),-12);break;
                case ArenaMap.Terminal:
                    foreach(int side in new[]{-1,1}){Box("Platform",new Vector3(side*20,.4f,0),new Vector3(8,.8f,47),wall);for(int z=-1;z<=1;z++){Box("Train",new Vector3(side*10,1.6f,z*14),new Vector3(5,3.2f,11),dark);Box("Train roof",new Vector3(side*10,3.25f,z*14),new Vector3(5.1f,.1f,11.1f),accent);for(int i=-1;i<=1;i++)Box("Window",new Vector3(side*12.55f,2,z*14+i*3),new Vector3(.1f,.8f,1.6f),wall);}Ramp(new Vector3(side*10,1.5f,24),new Vector3(4,.4f,10),18);}Crossing(3.5f);break;
                case ArenaMap.Circuit:
                    for(int i=-2;i<=2;i++){Box("Slalom barrier",new Vector3(i*8,.65f,i%2==0?5:-5),new Vector3(2,1.3f,9),wall);Box("Racing stripe",new Vector3(0,.025f,i*12),new Vector3(55,.03f,.15f),accent);}foreach(int side in new[]{-1,1}){Box("Wall run panel",new Vector3(side*24,2,0),new Vector3(1,4,26),wall);for(int i=-1;i<=1;i++)Box("Hurdle",new Vector3(i*8,.5f,side*15),new Vector3(2,1,1),dark);}break;
                case ArenaMap.Quarry:
                    for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++){float y=.6f+i*.8f;Box("Quarry terrace",new Vector3(side*(10+i*5),y,0),new Vector3(4,y*2,44-i*7),wall);Ramp(new Vector3(side*(10+i*5),y,-25+i*3),new Vector3(3,.3f,8),-12);}for(int z=-1;z<=1;z++)Box("Ore crate",new Vector3(0,.7f,z*17),new Vector3(5,1.4f,3),dark);break;
                case ArenaMap.Shipyard:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var p=new Vector3(x*17,1.3f,z*16);Box("Cargo container",p,new Vector3(9,2.6f,6),wall);Box("Container rib",p+Vector3.up*1.35f,new Vector3(9.1f,.1f,6.1f),accent);}Box("Crane gantry",new Vector3(0,7,0),new Vector3(51,1,2),accent);foreach(int s in new[]{-1,1})Box("Crane foot",new Vector3(s*25,3.5f,0),new Vector3(1,7,2),dark);Ramp(new Vector3(0,1.3f,23),new Vector3(6,.4f,10),15);break;
                case ArenaMap.Observatory:
                    Cylinder("Observation deck",Vector3.up,new Vector3(14,1,14),wall);Cylinder("Telescope mount",Vector3.up*3,new Vector3(3,1,3),dark);Box("Telescope",new Vector3(0,4,0),new Vector3(2,2,8),accent).transform.rotation=Quaternion.Euler(-30,20,0);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var p=new Vector3(Mathf.Sin(a)*20,1,Mathf.Cos(a)*20);Cylinder("Satellite deck",p,new Vector3(5,1,5),wall);Cylinder("Beacon",p+Vector3.up*2,new Vector3(.3f,1,.3f),accent);}Ramp(new Vector3(0,1,-10),new Vector3(5,.4f,8),-14);break;
                case ArenaMap.Aqueduct:
                    foreach(int x in new[]{-17,17})for(int z=-1;z<=1;z++){foreach(int s in new[]{-1,1})Box("Arch pillar",new Vector3(x+s*3,2.5f,z*18),new Vector3(1,5,2),wall);Box("Arch lintel",new Vector3(x,5,z*18),new Vector3(7,1,2),accent);}Box("Canal marker",new Vector3(0,.01f,0),new Vector3(6,.02f,52),dark);Crossing(2);break;
                case ArenaMap.Bazaar:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var p=new Vector3(x*17,0,z*17);Box("Market counter",p+Vector3.up*.6f,new Vector3(7,1.2f,4),wall);foreach(int s in new[]{-1,1})Box("Awning pole",p+new Vector3(s*3,2,0),new Vector3(.2f,4,.2f),dark);Box("Awning",p+Vector3.up*4,new Vector3(8,.2f,5),accent);}break;
                case ArenaMap.DataCenter:
                    foreach(int x in new[]{-22,-11,11,22})for(int z=-1;z<=1;z++){var p=new Vector3(x,1.6f,z*16);Box("Server rack",p,new Vector3(3,3.2f,9),dark);for(int i=0;i<3;i++)Box("Status stripe",p+new Vector3(1.55f,-.6f+i*.6f,0),new Vector3(.1f,.12f,7),accent);}Crossing(3.4f);break;
                case ArenaMap.Canyon:
                    for(int i=0;i<10;i++){float a=i*Mathf.PI/5;var p=new Vector3(Mathf.Cos(a)*20,2+i%3,Mathf.Sin(a)*20);var rock=Box("Rock spire",p,new Vector3(4,4+i%3*2,5),wall);rock.transform.rotation=Quaternion.Euler(0,i*31,8);}Crossing(3);break;
                case ArenaMap.Training:
                    for(int i=-2;i<=2;i++){Box("Vault hurdle",new Vector3(i*8,.5f,-18),new Vector3(3,1,2),wall);Box("Mantle block",new Vector3(i*8,1.2f,0),new Vector3(3,2.4f,3),wall);Box("Wall run trainer",new Vector3(i*8,2,18),new Vector3(1,4,8),dark);}break;
            }
        }
        void Crossing(float height)
        {
            Box("Raised crossing",new Vector3(0,height,0),new Vector3(28,.4f,4),wall);
            Ramp(new Vector3(0,height*.5f,-9),new Vector3(5,.4f,18),-Mathf.Atan(height/18)*Mathf.Rad2Deg);
            Ramp(new Vector3(0,height*.5f,9),new Vector3(5,.4f,18),Mathf.Atan(height/18)*Mathf.Rad2Deg);
        }
        public void SetTheme(int theme)
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            Color sky=theme==1?new Color(.48f,.61f,.78f):theme==2?new Color(.47f,.30f,.28f):new Color(.13f,.18f,.29f);
            RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=sky*.65f;RenderSettings.ambientGroundColor=sky*.28f;
            RenderSettings.fogColor=theme==1?new Color(.43f,.55f,.68f):theme==2?new Color(.40f,.23f,.20f):new Color(.055f,.075f,.12f);
            RenderSettings.fogDensity=theme==1?.0035f:theme==2?.0045f:.006f;
            foreach(var light in GetComponentsInChildren<Light>())if(light.type==LightType.Directional)
            {
                light.color=theme==1?new Color(1,.97f,.91f):theme==2?new Color(1,.64f,.39f):new Color(.58f,.71f,1);
                light.intensity=theme==1?1.6f:theme==2?1.2f:.75f;light.shadowBias=.025f;light.shadowNormalBias=.2f;
                light.transform.rotation=Quaternion.Euler(theme==2?18:theme==1?52:40,-30,0);
            }
        }
    }
}
