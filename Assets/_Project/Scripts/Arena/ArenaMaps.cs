using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
namespace ParkourTag.Arena
{
    public enum ArenaMap { Skyline, Reactor, Overgrowth, Hangar, Dunes, Iceworks, Labyrinth, Citadel, Foundry, Garden, Terminal, Circuit, Quarry, Shipyard, Observatory, Aqueduct, Bazaar, DataCenter, Canyon, Training, SolarArray, SkyGardens, Floodgate, OrbitalDock, Raceway, Substation, StackCity, Dojo, Workshop, NeonBoulevard, CrystalCavern, Ruins, TurbineHall, ResearchWing, HydroStation, Clocktower, Redwood, Spaceport, Smelter, Overpass, Sanctuary, StorageGrid, RooftopMarket, PrismLab, GrandArena }
    public sealed partial class ArenaMaps : MonoBehaviour
    {
        public readonly List<Vector3> Spawns = new List<Vector3>();
        public readonly List<Vector3> Pickups = new List<Vector3>();
        public readonly List<Vector3> LaunchPads = new List<Vector3>();
        public readonly List<Vector3> Portals = new List<Vector3>();
        public readonly List<Vector3> SlowZones = new List<Vector3>();
        public readonly List<Vector3> RechargePads=new List<Vector3>();
        public readonly List<Vector3> BoostLanes=new List<Vector3>();
        readonly List<Material> materials=new List<Material>();
        Material ground, wall, accent, dark, foliage;
        public static readonly string[] Titles={"SKYLINE", "REACTOR", "OVERGROWTH", "HANGAR 09", "DUNES", "ICEWORKS", "LABYRINTH", "CITADEL", "FOUNDRY", "ZEN GARDEN", "TERMINAL", "VELOCITY CIRCUIT", "QUARRY", "SHIPYARD", "OBSERVATORY", "AQUEDUCT", "NIGHT BAZAAR", "DATA CENTER", "CANYON", "TRAINING COMPLEX","SOLAR ARRAY","SKY GARDENS","FLOODGATE","ORBITAL DOCK","RACEWAY","SUBSTATION","STACK CITY","DOJO","MAP WORKSHOP","NEON BOULEVARD","CRYSTAL CAVERN","FORGOTTEN RUINS","TURBINE HALL","RESEARCH WING","HYDRO STATION","CLOCKTOWER","REDWOOD","SPACEPORT","SMELTER","OVERPASS","SANCTUARY","STORAGE GRID","ROOFTOP MARKET","PRISM LAB","GRAND ARENA"};
        public static readonly string[] Descriptions={"Rooftops, ramps and risky shortcuts", "Fast lanes through a neon power station", "Ancient ruins reclaimed by the forest", "Cargo bays, wing decks and launch routes", "Sandstone arches and stepped ruins", "Slick floors and crystalline cover", "A grid of corridors with overhead escapes", "A tiered fortress with four approach ramps", "Furnace lanes and a raised service crossing", "Garden terraces and a central pavilion", "Train roofs, platforms and crossovers", "Hurdles, slalom gates and long sprint lanes", "Stepped mining terraces and a central pit", "Cargo stacks, crane beams and loading ramps", "Circular telescope platforms and radial cover", "Arches, canal crossings and high walkways", "Market stalls and narrow escape lanes", "Server aisles and maintenance decks", "Rock spires and a canyon crossing", "Movement lanes, hurdles and wall-run panels","Tilted panel lanes and maintenance cover","Raised garden islands and connecting decks","Gatehouse arches and service bridges","Docking pods and a central approach","Parallel lanes, ramps and turning barriers","Transformer cells and raised crossings","Stacked blocks with multiple roof heights","Training courts, gates and precision hurdles","Deterministic seeded layouts with saved recipe slots","Three street lanes with raised crossings","Crystal clusters and a ring of cover","Broken arches and stepped ruins","Turbine housings and service bridges","Lab pods with multiple escape lanes","Tanks, pipes and central walkways","A tiered clock structure and outer cover","Forest trunks and raised clearings","Landing pods and docking cover","Furnace rows and overhead maintenance","Parallel overpasses and ground routes","Courts and central pavilion approaches","Alternating container heights","Market roofs and alley shortcuts","Diagonal barriers and central platforms","A ring of obstacles around a champion platform"};
        public MapRecipe Recipe=new MapRecipe();
        public readonly List<Vector3> ZipStarts=new List<Vector3>(),ZipEnds=new List<Vector3>(),GravityZones=new List<Vector3>();
        public void Build(ArenaMap map)
        {
            Color[] glows={new Color(.1f,.85f,1),new Color(1,.35f,.08f),new Color(.55f,1,.28f),new Color(.65f,.4f,1),new Color(1,.7f,.25f),new Color(.4f,.9f,1),new Color(1,.25f,.65f),new Color(.9f,.7f,.3f)};
            Color glow=glows[(int)map%glows.Length];
            ground=Mat(map==ArenaMap.Overgrowth?new Color(.12f,.19f,.16f):map==ArenaMap.Dunes?new Color(.36f,.24f,.13f):map==ArenaMap.Iceworks?new Color(.2f,.35f,.42f):new Color(.06f,.09f,.15f));
            wall=Mat(map==ArenaMap.Overgrowth?new Color(.3f,.36f,.29f):map==ArenaMap.Dunes?new Color(.65f,.45f,.26f):map==ArenaMap.Iceworks?new Color(.55f,.75f,.82f):new Color(.22f,.29f,.4f));
            accent=Mat(glow,true); dark=Mat(new Color(.035f,.045f,.075f)); foliage=Mat(new Color(.07f,.3f,.16f));
            Box("Arena foundation",new Vector3(0,-.6f,0),new Vector3(80,1.2f,80),ground);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Boundary",new Vector3(side*40,2,0),new Vector3(1,5,81),wall);
                Box("Boundary",new Vector3(0,2,side*40),new Vector3(81,5,1),wall);
                Box("Light rail",new Vector3(side*39.4f,2.8f,0),new Vector3(.12f,.15f,78),accent);
                Box("Light rail",new Vector3(0,2.8f,side*39.4f),new Vector3(78,.15f,.12f),accent);
            }
            switch(map){case ArenaMap.Skyline:Skyline();break;case ArenaMap.Reactor:Reactor();break;case ArenaMap.Overgrowth:Forest();break;case ArenaMap.Hangar:Hangar();break;case ArenaMap.Dunes:Dunes();break;case ArenaMap.Iceworks:Iceworks();break;case ArenaMap.Labyrinth:Labyrinth();break;case ArenaMap.Citadel:Citadel();break;default:if((int)map>=29)BuildFinalMap(map);else if((int)map>=20)BuildAscensionMap(map);else BuildNewMap(map);break;}
            // Deliberately clear perimeter pads keep initial spawns away from roof obstructions.
            foreach(var p in new[]{new Vector3(-32,0,-32),new Vector3(32,0,32),new Vector3(-32,0,32),new Vector3(32,0,-32),new Vector3(0,0,-33),new Vector3(0,0,33),new Vector3(-33,0,0),new Vector3(33,0,0),new Vector3(-20,0,-30),new Vector3(20,0,30),new Vector3(-30,0,20),new Vector3(30,0,-20)})
            {Spawns.Add(p+Vector3.up*.15f); Box("Spawn pad",p+Vector3.up*.025f,new Vector3(2.5f,.05f,2.5f),accent);}
            foreach(var p in new[]{new Vector3(-25,1,0),new Vector3(25,1,0),new Vector3(0,1,-25),new Vector3(0,1,25)}) Pickups.Add(p);
            foreach(var p in new[]{new Vector3(-28,.1f,-10),new Vector3(28,.1f,10)}){LaunchPads.Add(p);Cylinder("Launch pad",p,new Vector3(2,.1f,2),accent);}
            foreach(var p in new[]{new Vector3(-28,0,28),new Vector3(28,0,-28)}){Portals.Add(p);Cylinder("Portal pad",p+Vector3.up*.1f,new Vector3(2,.1f,2),accent);Box("Portal upright",p+new Vector3(-1.8f,2,0),new Vector3(.2f,4,.2f),accent);Box("Portal upright",p+new Vector3(1.8f,2,0),new Vector3(.2f,4,.2f),accent);Box("Portal header",p+new Vector3(0,4,0),new Vector3(3.8f,.2f,.2f),accent);}
            foreach(var p in new[]{new Vector3(-12,.025f,27),new Vector3(12,.025f,-27)}){SlowZones.Add(p);Cylinder("Slow field",p,new Vector3(5,.025f,5),Mat(new Color(.5f,.16f,.7f),true));}
            foreach(var p in new[]{new Vector3(-24,.04f,-24),new Vector3(24,.04f,24)}){RechargePads.Add(p);Cylinder("Energy station",p,new Vector3(3,.04f,3),Mat(new Color(.2f,1,.4f),true));}
            foreach(var p in new[]{new Vector3(-33,.03f,-14),new Vector3(33,.03f,14)}){BoostLanes.Add(p);Box("Speed lane",p,new Vector3(3,.04f,12),accent);}
            BuildNewTraversal();
            gameObject.AddComponent<ArenaEnvironment>().Build(map);
            Physics.SyncTransforms();
            var surface=gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.Children; surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            int player=LayerMask.NameToLayer("Player");int mask=player<0?~0:~((1<<player)|(1<<30)|(1<<31));
            for(int i=0;i<Spawns.Count;i++)
            {
                bool found=false;Vector3 original=Spawns[i];
                for(int ring=0;ring<5&&!found;ring++)for(int step=0;step<8&&!found;step++)
                {
                    float angle=step*Mathf.PI/4;var sample=original+new Vector3(Mathf.Cos(angle)*ring*1.5f,0,Mathf.Sin(angle)*ring*1.5f);
                    if(!NavMesh.SamplePosition(sample,out var hit,1.5f,NavMesh.AllAreas))continue;
                    var point=hit.position+Vector3.up*.12f;
                    if(Physics.CheckCapsule(point+Vector3.up*.4f,point+Vector3.up*1.4f,.36f,mask,QueryTriggerInteraction.Ignore))continue;
                    if(Spawns.Take(i).Any(p=>Vector3.Distance(p,point)<2))continue;
                    Spawns[i]=point;found=true;
                }
                if(!found)throw new System.InvalidOperationException("No safe navigable spawn on "+map+" for slot "+i);
            }
            RenderSettings.ambientLight=new Color(.48f,.56f,.68f); RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.055f,.075f,.12f); RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.006f;
            var sun=new GameObject("Arena sun").AddComponent<Light>(); sun.transform.SetParent(transform); sun.type=LightType.Directional; sun.intensity=1.3f; sun.shadows=LightShadows.Soft; sun.transform.rotation=Quaternion.Euler(55,-30,0);
        }
        void Skyline()
        {
            foreach(int x in new[]{-17,17}) foreach(int z in new[]{-17,17})
            {
                Box("Roof block",new Vector3(x,2,z),new Vector3(12,4,12),wall);
                Box("Roof edge",new Vector3(x,4.05f,z),new Vector3(12.4f,.1f,12.4f),accent);
                Ramp(new Vector3(x,2,z-11),new Vector3(5,.4f,12),-20);
                Box("AC cover",new Vector3(x+3,5,z+3),new Vector3(2,1.8f,2),dark);
            }
            Box("Central bridge",new Vector3(0,4,17),new Vector3(24,.5f,4),wall);
            Box("Central bridge",new Vector3(0,4,-17),new Vector3(24,.5f,4),wall);
            for(int i=-2;i<=2;i++) Box("Vault barrier",new Vector3(i*4,.65f,0),new Vector3(2.4f,1.3f,4),wall);
            for(int i=0;i<12;i++) {float a=i*Mathf.PI/6; var pos=new Vector3(Mathf.Cos(a)*57,7+i%4*3,Mathf.Sin(a)*57); Box("Distant skyline",pos,new Vector3(9,14+i%4*6,9),dark);}
        }
        void Reactor()
        {
            Cylinder("Reactor core",new Vector3(0,3,0),new Vector3(5,3,5),dark);
            Cylinder("Core glow",new Vector3(0,6.1f,0),new Vector3(5.1f,.1f,5.1f),accent);
            for(int i=0;i<4;i++)
            {
                var lane=new GameObject("Industrial lane"); lane.transform.SetParent(transform); lane.transform.rotation=Quaternion.Euler(0,i*90,0);
                for(int j=0;j<3;j++)
                {
                    var o=Box("Cover stack",new Vector3(10+j*7,1.6f,8),new Vector3(4,3.2f,6),wall); o.transform.SetParent(lane.transform,false);
                    var beam=Box("Signal strip",new Vector3(10+j*7,3.25f,8),new Vector3(4.1f,.1f,6.1f),accent); beam.transform.SetParent(lane.transform,false);
                }
                var deck=Box("Catwalk",new Vector3(18,4,-8),new Vector3(22,.4f,4),wall); deck.transform.SetParent(lane.transform,false);
                var ramp=Ramp(new Vector3(6,2,-8),new Vector3(4,.4f,12),-20); ramp.transform.SetParent(lane.transform,false); ramp.transform.localRotation=Quaternion.Euler(-20,90,0);
            }
        }
        void Forest()
        {
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5; var p=new Vector3(Mathf.Cos(a)*18,0,Mathf.Sin(a)*18);
                Box("Ruined pillar",p+Vector3.up*2,new Vector3(2,4+i%3,2),wall);
                if(i%2==0) Box("Broken wall",p+new Vector3(3,.65f,0),new Vector3(5,1.3f,1),wall);
            }
            for(int i=0;i<8;i++) {float a=i*Mathf.PI/4; var p=new Vector3(Mathf.Cos(a)*29,0,Mathf.Sin(a)*29); Cylinder("Tree trunk",p+Vector3.up*3,new Vector3(.8f,3,.8f),dark); Sphere("Tree canopy",p+Vector3.up*7,new Vector3(6,6,6),foliage);}
            Box("Temple platform",new Vector3(0,1,0),new Vector3(12,2,12),wall);
            Ramp(new Vector3(0,1,-9),new Vector3(6,.4f,8),-15);
            Ramp(new Vector3(0,1,9),new Vector3(6,.4f,8),15);
            Box("Temple gate",new Vector3(0,5,0),new Vector3(12,1,2),accent);
            Box("Gate pillar",new Vector3(-5,3,0),new Vector3(1,4,2),wall); Box("Gate pillar",new Vector3(5,3,0),new Vector3(1,4,2),wall);
        }
        void Hangar()
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box("Shuttle fuselage",new Vector3(side*15,2,0),new Vector3(7,4,21),wall);
                Box("Shuttle wings",new Vector3(side*15,3,-2),new Vector3(18,.5f,8),dark);
                Box("Engine glow",new Vector3(side*15,2,-10.6f),new Vector3(5,2,.15f),accent);
                Ramp(new Vector3(side*15,2,16),new Vector3(5,.4f,12),20);
                for(int i=0;i<3;i++)Box("Cargo crate",new Vector3(side*(6+i*7),.7f,-21),new Vector3(3,1.4f,3),wall);
                Box("Service gantry",new Vector3(side*24,6,0),new Vector3(1,1,35),accent);
            }
            Box("Control bridge",new Vector3(0,4,0),new Vector3(24,.4f,4),wall);
        }
        void Dunes()
        {
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                var p=new Vector3(x*17,0,z*17);
                Box("Sandstone base",p+Vector3.up*.6f,new Vector3(9,1.2f,9),wall);
                Box("Stepped ruin",p+Vector3.up*1.7f,new Vector3(6,1,6),wall);
                Box("Stepped ruin top",p+Vector3.up*2.7f,new Vector3(3,1,3),wall);
                for(int side=-1;side<=1;side+=2)Box("Arch pillar",p+new Vector3(side*4,3,0),new Vector3(1,6,2),wall);
                Box("Arch lintel",p+Vector3.up*6,new Vector3(9,1,2),accent);
            }
            for(int i=-2;i<=2;i++)Box("Sunken cover",new Vector3(i*5,.6f,0),new Vector3(2,1.2f,3),wall);
        }
        void Iceworks()
        {
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)
            {
                var p=new Vector3(side*(10+i%2*8),2,-21+i*14);
                var ice=Box("Ice crystal",p,new Vector3(3,4+i%2*2,5),wall);ice.transform.rotation=Quaternion.Euler(0,30*side,12*side);
            }
            Box("Ice shelf",new Vector3(0,3,0),new Vector3(12,.5f,18),wall);
            Ramp(new Vector3(0,1.5f,-13),new Vector3(6,.4f,12),-15);
            Ramp(new Vector3(0,1.5f,13),new Vector3(6,.4f,12),15);
            for(int i=-2;i<=2;i++)Box("Floor seam",new Vector3(0,.02f,i*12),new Vector3(65,.03f,.1f),accent);
        }
        void Labyrinth()
        {
            for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++)
            {
                if(x==0&&z==0)continue;
                var p=new Vector3(x*10,1.6f,z*10);
                bool horizontal=(x+z)%2==0;
                Box("Maze wall",p,horizontal?new Vector3(6,3.2f,1):new Vector3(1,3.2f,6),wall);
                Box("Wall cap",p+Vector3.up*1.65f,horizontal?new Vector3(6.1f,.1f,1.1f):new Vector3(1.1f,.1f,6.1f),accent);
            }
            Box("Skywalk",new Vector3(0,3.3f,0),new Vector3(45,.3f,2),dark);
            Ramp(new Vector3(-26,1.65f,0),new Vector3(13,.4f,3),-15).transform.rotation=Quaternion.Euler(0,0,15);
        }
        void Citadel()
        {
            Box("Fortress podium",new Vector3(0,1.4f,0),new Vector3(20,2.8f,20),wall);
            Box("Keep",new Vector3(0,3.6f,0),new Vector3(7,1.6f,7),wall);
            for(int i=0;i<4;i++)
            {
                var pivot=new GameObject("Fortress approach");pivot.transform.SetParent(transform);pivot.transform.rotation=Quaternion.Euler(0,i*90,0);
                var ramp=Ramp(new Vector3(0,1.4f,-15),new Vector3(6,.4f,13),-12);ramp.transform.SetParent(pivot.transform,false);
                for(int x=-1;x<=1;x+=2){var tower=Cylinder("Watchtower",new Vector3(x*13,3,-13),new Vector3(2,3,2),wall);tower.transform.SetParent(pivot.transform,false);}
                var cover=Box("Outer barricade",new Vector3(0,.7f,-25),new Vector3(8,1.4f,2),wall);cover.transform.SetParent(pivot.transform,false);
            }
        }
        GameObject Ramp(Vector3 p,Vector3 s,float angle) {var o=Box("Parkour ramp",p,s,wall); o.transform.rotation=Quaternion.Euler(angle,0,0); return o;}
        GameObject Box(string n,Vector3 p,Vector3 s,Material m)=>Shape(PrimitiveType.Cube,n,p,s,m);
        GameObject Cylinder(string n,Vector3 p,Vector3 s,Material m)=>Shape(PrimitiveType.Cylinder,n,p,s,m);
        GameObject Sphere(string n,Vector3 p,Vector3 s,Material m)=>Shape(PrimitiveType.Sphere,n,p,s,m);
        GameObject Shape(PrimitiveType t,string n,Vector3 p,Vector3 s,Material m) {var o=GameObject.CreatePrimitive(t); o.name=n; o.transform.SetParent(transform); o.transform.position=p; o.transform.localScale=s; o.GetComponent<Renderer>().sharedMaterial=m; return o;}
        Material Mat(Color c,bool emission=false) {var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");var m=new Material(shader);m.color=c;if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*2);}materials.Add(m);return m;}
        void OnDestroy() {foreach(var m in materials) if(m) Destroy(m);}
    }
}
