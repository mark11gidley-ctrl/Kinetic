using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaMaps
    {
        void BuildAscensionMap(ArenaMap map)
        {
            if(map==ArenaMap.Workshop)
            {
                foreach(var b in BlueprintGenerator.Build(Recipe)){var o=Box("Seeded "+b.Kind,new Vector3(b.X,b.Y,b.Z),new Vector3(b.Width,b.Height,b.Depth),b.Kind==0?dark:wall);o.transform.rotation=Quaternion.Euler(b.Pitch,0,0);if(b.Kind!=3)Box("Route cap",new Vector3(b.X,b.Y+b.Height*.5f+.03f,b.Z),new Vector3(b.Width,.06f,b.Depth),accent);}return;
            }
            switch(map)
            {
                case ArenaMap.SolarArray:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var o=Box("Solar panel",new Vector3(x*16,1.4f,z*17),new Vector3(8,.3f,8),dark);o.transform.rotation=Quaternion.Euler(-15,0,0);Box("Panel support",new Vector3(x*16,.6f,z*17),new Vector3(1,1.2f,5),wall);Box("Panel edge",new Vector3(x*16,2.5f,z*17+4),new Vector3(8,.12f,.15f),accent);}break;
                case ArenaMap.SkyGardens:
                    foreach(int x in new[]{-16,16})foreach(int z in new[]{-16,16}){Box("Garden island",new Vector3(x,1.5f,z),new Vector3(10,3,10),wall);Box("Hedge",new Vector3(x+3,3.6f,z),new Vector3(2,1.2f,8),foliage);Ramp(new Vector3(x,1.5f,z-9),new Vector3(4,.3f,12),-15);}Box("Garden bridge",new Vector3(0,3,16),new Vector3(24,.3f,3),accent);Box("Garden bridge",new Vector3(0,3,-16),new Vector3(24,.3f,3),accent);break;
                case ArenaMap.Floodgate:
                    foreach(int x in new[]{-17,0,17}){foreach(int side in new[]{-1,1})Box("Gatehouse pillar",new Vector3(x+side*4,2.5f,0),new Vector3(1,5,5),wall);Box("Gatehouse walkway",new Vector3(x,5,0),new Vector3(10,.5f,5),accent);for(int z=-1;z<=1;z+=2)Box("Pump cover",new Vector3(x,.7f,z*19),new Vector3(5,1.4f,4),dark);}Ramp(new Vector3(0,2.5f,-15),new Vector3(5,.4f,28),-10);break;
                case ArenaMap.OrbitalDock:
                    for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var p=new Vector3(Mathf.Sin(a)*20,1.5f,Mathf.Cos(a)*20);Cylinder("Dock pod",p,new Vector3(6,1.5f,6),wall);Cylinder("Dock rim",p+Vector3.up*1.55f,new Vector3(6.1f,.06f,6.1f),accent);}Crossing(2);break;
                case ArenaMap.Raceway:
                    for(int x=-2;x<=2;x++){Box("Lane separator",new Vector3(x*9,1,0),new Vector3(1,2,24),wall);for(int z=-1;z<=1;z+=2){Ramp(new Vector3(x*9+3,1,z*19),new Vector3(4,.3f,9),z*12);Box("Turn marker",new Vector3(x*9,.7f,z*25),new Vector3(2,1.4f,2),accent);}}break;
                case ArenaMap.Substation:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var p=new Vector3(x*17,1.3f,z*17);Box("Transformer",p,new Vector3(6,2.6f,5),wall);for(int i=-1;i<=1;i++)Cylinder("Insulator",p+new Vector3(i*1.6f,1.8f,0),new Vector3(.5f,.5f,.5f),accent);}Crossing(3);break;
                case ArenaMap.StackCity:
                    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){float h=1.5f+((x+z+4)%3);Box("Roof stack",new Vector3(x*17,h*.5f,z*17),new Vector3(9,h,9),wall);Box("Roof trim",new Vector3(x*17,h+.04f,z*17),new Vector3(9.1f,.08f,9.1f),accent);Ramp(new Vector3(x*17,h*.5f,z*17-8),new Vector3(4,.3f,10),-Mathf.Atan(h/10)*Mathf.Rad2Deg);}break;
                case ArenaMap.Dojo:
                    Box("Dojo mat",new Vector3(0,.15f,0),new Vector3(18,.3f,18),dark);foreach(int side in new[]{-1,1}){Box("Dojo wall",new Vector3(side*20,2,0),new Vector3(1,4,30),wall);for(int i=-2;i<=2;i++)Box("Precision hurdle",new Vector3(i*7,.55f,side*20),new Vector3(3,1.1f,2),wall);}foreach(int x in new[]{-7,7}){Box("Gate pillar",new Vector3(x,2.5f,0),new Vector3(.8f,5,.8f),wall);}Box("Dojo gate",new Vector3(0,5,0),new Vector3(16,.6f,1),accent);break;
            }
        }
        void BuildNewTraversal()
        {
            foreach(int side in new[]{-1,1})
            {
                var start=new Vector3(side*32,2,-side*20);var end=new Vector3(side*32,2,side*20);ZipStarts.Add(start);ZipEnds.Add(end);
                var cable=new GameObject("Ride cable").AddComponent<LineRenderer>();cable.transform.SetParent(transform);cable.sharedMaterial=accent;cable.positionCount=2;cable.SetPosition(0,start);cable.SetPosition(1,end);cable.startWidth=cable.endWidth=.06f;
                var marker=Cylinder("Zipline interaction marker",start-Vector3.up*1.9f,new Vector3(2,.08f,2),accent);marker.GetComponent<Collider>().enabled=false;Destroy(marker.GetComponent<Collider>());
                var gravity=new Vector3(side*10,1,side*28);GravityZones.Add(gravity);var ring=Cylinder("Low gravity zone",gravity-Vector3.up*.96f,new Vector3(8,.025f,8),accent);ring.GetComponent<Collider>().enabled=false;Destroy(ring.GetComponent<Collider>());
            }
        }
    }
}
