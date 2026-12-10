using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaMaps
    {
        void BuildFinalMap(ArenaMap map)
        {
            switch(map)
            {
                case ArenaMap.NeonBoulevard:
                    foreach(int x in new[]{-17,17})for(int z=-1;z<=1;z++){Box("Street building",new Vector3(x,1.6f,z*17),new Vector3(9,3.2f,9),wall);Box("Neon canopy",new Vector3(x,3.25f,z*17),new Vector3(9.2f,.1f,9.2f),accent);}Box("Street crossing",new Vector3(0,3.2f,0),new Vector3(26,.4f,4),dark);Ramp(new Vector3(0,1.6f,-10),new Vector3(5,.4f,18),-10);break;
                case ArenaMap.CrystalCavern:
                    for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var p=new Vector3(Mathf.Sin(a)*20,1.8f+i%3*.4f,Mathf.Cos(a)*20);var crystal=Box("Crystal formation",p,new Vector3(2,3.6f+i%3,4),wall);crystal.transform.rotation=Quaternion.Euler(0,i*35,12);Box("Crystal shard",p+new Vector3(2,-1,0),new Vector3(1,1.5f,2),accent);}Cylinder("Central crystal shelf",Vector3.up*.8f,new Vector3(10,.8f,10),dark);break;
                case ArenaMap.Ruins:
                    for(int x=-1;x<=1;x++)foreach(int z in new[]{-18,18}){var p=new Vector3(x*17,0,z);foreach(int s in new[]{-1,1})Box("Broken arch foot",p+new Vector3(s*3,1.8f,0),new Vector3(1,3.6f,2),wall);Box("Broken arch lintel",p+Vector3.up*3.8f,new Vector3(7,.6f,2),dark);}for(int i=0;i<3;i++)Box("Temple step",Vector3.up*(.4f+i*.8f),new Vector3(14-i*4,.8f,14-i*4),wall);break;
                case ArenaMap.TurbineHall:
                    foreach(int x in new[]{-16,16})foreach(int z in new[]{-16,16}){Cylinder("Turbine housing",new Vector3(x,1.5f,z),new Vector3(7,1.5f,7),wall);Box("Turbine service hood",new Vector3(x,3.3f,z),new Vector3(8,.4f,3),accent);}Crossing(3.4f);break;
                case ArenaMap.ResearchWing:
                    foreach(int x in new[]{-18,18})for(int z=-1;z<=1;z++){Box("Research pod",new Vector3(x,1.4f,z*16),new Vector3(7,2.8f,10),wall);Box("Pod viewport",new Vector3(x*.79f,1.6f,z*16),new Vector3(.12f,.8f,6),accent);}for(int z=-1;z<=1;z++)Box("Lab counter",new Vector3(0,.7f,z*15),new Vector3(7,1.4f,3),dark);break;
                case ArenaMap.HydroStation:
                    foreach(int x in new[]{-17,17})foreach(int z in new[]{-17,17}){Cylinder("Water tank",new Vector3(x,2,z),new Vector3(7,2,7),wall);Cylinder("Tank rim",new Vector3(x,4.08f,z),new Vector3(7.2f,.08f,7.2f),accent);}for(int i=-2;i<=2;i++)Box("Pipe crossing",new Vector3(i*5,.6f,0),new Vector3(2,1.2f,10),dark);Crossing(4);break;
                case ArenaMap.Clocktower:
                    Cylinder("Clock podium",Vector3.up,new Vector3(16,1,16),wall);Cylinder("Clock body",Vector3.up*3,new Vector3(5,2,5),dark);Box("Clock face",new Vector3(0,4,-2.6f),new Vector3(3,3,.1f),accent);foreach(int s in new[]{-1,1})Ramp(new Vector3(0,1,s*12),new Vector3(5,.4f,12),s*10);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Box("Outer cover",new Vector3(Mathf.Sin(a)*22,.6f,Mathf.Cos(a)*22),new Vector3(3,1.2f,3),wall);}break;
                case ArenaMap.Redwood:
                    for(int i=0;i<10;i++){float a=i*Mathf.PI/5;var p=new Vector3(Mathf.Sin(a)*22,0,Mathf.Cos(a)*22);Cylinder("Redwood trunk",p+Vector3.up*3,new Vector3(1.5f,3,1.5f),wall);Sphere("Redwood canopy",p+Vector3.up*8,new Vector3(5,5,5),foliage);}Box("Forest deck",Vector3.up*1.4f,new Vector3(13,.4f,13),dark);Ramp(new Vector3(0,.7f,-10),new Vector3(5,.3f,10),-8);break;
                case ArenaMap.Spaceport:
                    foreach(int x in new[]{-18,18}){Box("Landing craft",new Vector3(x,1.2f,0),new Vector3(7,2.4f,22),wall);Box("Landing wing",new Vector3(x,2,-3),new Vector3(13,.4f,7),dark);Box("Engine bank",new Vector3(x,1.4f,-11.2f),new Vector3(5,1,.2f),accent);Ramp(new Vector3(x,1.2f,16),new Vector3(5,.3f,10),14);}for(int i=-1;i<=1;i++)Box("Dock crate",new Vector3(0,.7f,i*17),new Vector3(5,1.4f,3),wall);break;
                case ArenaMap.Smelter:
                    for(int x=-1;x<=1;x++)foreach(int z in new[]{-17,17}){Box("Furnace block",new Vector3(x*16,1.8f,z),new Vector3(7,3.6f,7),wall);Box("Furnace glow",new Vector3(x*16,2,z*.79f),new Vector3(5,1.4f,.12f),accent);}for(int i=-2;i<=2;i++)Box("Conveyor hurdle",new Vector3(i*8,.65f,0),new Vector3(3,1.3f,4),dark);break;
                case ArenaMap.Overpass:
                    foreach(int x in new[]{-16,16}){Box("Overpass deck",new Vector3(x,3,0),new Vector3(7,.4f,35),wall);foreach(int z in new[]{-12,12})Box("Overpass pillar",new Vector3(x,1.5f,z),new Vector3(2,3,2),dark);Ramp(new Vector3(x,1.5f,-23),new Vector3(5,.4f,12),-15);}Box("Cross bridge",new Vector3(0,3,0),new Vector3(28,.4f,4),accent);break;
                case ArenaMap.Sanctuary:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){if(x==0&&z==0)continue;Box("Sanctuary plinth",new Vector3(x*17,.45f,z*17),new Vector3(7,.9f,7),wall);Cylinder("Sanctuary pillar",new Vector3(x*17,2.5f,z*17),new Vector3(1,2,1),dark);}Box("Sanctuary altar",Vector3.up*.7f,new Vector3(8,1.4f,8),accent);break;
                case ArenaMap.StorageGrid:
                    for(int x=-2;x<=2;x++)for(int z=-1;z<=1;z++){float h=(x+z+4)%3==0?3.2f:1.3f;Box("Storage stack",new Vector3(x*9,h*.5f,z*18),new Vector3(5,h,7),wall);Box("Stack strip",new Vector3(x*9,h+.04f,z*18),new Vector3(5.1f,.08f,7.1f),accent);}break;
                case ArenaMap.RooftopMarket:
                    foreach(int x in new[]{-17,17})foreach(int z in new[]{-17,17}){Box("Market roof",new Vector3(x,1.2f,z),new Vector3(10,2.4f,10),wall);Box("Market awning",new Vector3(x,4,z),new Vector3(8,.2f,4),accent);foreach(int s in new[]{-1,1})Box("Awning foot",new Vector3(x+s*3,3.2f,z),new Vector3(.2f,1.6f,.2f),dark);Ramp(new Vector3(x,1.2f,z-8),new Vector3(4,.3f,9),-15);}break;
                case ArenaMap.PrismLab:
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var o=Box("Prism barrier",new Vector3(Mathf.Sin(a)*18,1.5f,Mathf.Cos(a)*18),new Vector3(7,3,1),wall);o.transform.rotation=Quaternion.Euler(0,45+i*45,0);}Box("Prism platform",Vector3.up*.9f,new Vector3(8,1.8f,8),accent);Ramp(new Vector3(0,.9f,-8),new Vector3(4,.3f,8),-12);break;
                case ArenaMap.GrandArena:
                    for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var p=new Vector3(Mathf.Sin(a)*21,0,Mathf.Cos(a)*21);Box("Champion barrier",p+Vector3.up*.65f,new Vector3(3,1.3f,3),wall);if(i%3==0)Cylinder("Arena column",p+Vector3.up*3,new Vector3(1,3,1),dark);}Cylinder("Champion platform",Vector3.up*.6f,new Vector3(12,.6f,12),wall);Cylinder("Champion rim",Vector3.up*1.25f,new Vector3(12.2f,.05f,12.2f),accent);break;
            }
        }
    }
}
