using System.Collections.Generic;
using UnityEngine;
namespace ParkourTag.Arena
{
    // Original procedural surfaces and set dressing; no downloaded assets.
    public sealed class ArenaEnvironment : MonoBehaviour
    {
        readonly List<Material> owned=new List<Material>();
        readonly List<Texture2D> textures=new List<Texture2D>();
        Transform detail;
        Material steel,glass,concrete,leaves,wood;
        int budget=700;
        public void Build(ArenaMap map)
        {
            detail=new GameObject("Kinetic environment detail").transform;detail.SetParent(transform,false);
            bool natural=map==ArenaMap.Redwood||map==ArenaMap.Overgrowth||map==ArenaMap.Garden||map==ArenaMap.Sanctuary||map==ArenaMap.SkyGardens;
            bool desert=map==ArenaMap.Dunes||map==ArenaMap.Canyon||map==ArenaMap.Quarry||map==ArenaMap.Ruins;
            bool industrial=map==ArenaMap.Foundry||map==ArenaMap.Reactor||map==ArenaMap.TurbineHall||map==ArenaMap.Substation||map==ArenaMap.Smelter||map==ArenaMap.Shipyard;
            var stone=Texture(desert?2:0);var metal=Texture(1);
            var replacements=new Dictionary<Material,Material>();
            var originals=GetComponentsInChildren<MeshRenderer>();
            foreach(var renderer in originals)
            {
                if(renderer.name=="Arena foundation")renderer.gameObject.AddComponent<ArenaSurface>().Kind=natural||desert?2:industrial?1:0;
                var source=renderer.sharedMaterial;if(!source)continue;
                if(source.HasProperty("_EmissionColor")&&source.GetColor("_EmissionColor").maxColorComponent>.3f)continue;
                if(!replacements.TryGetValue(source,out var material))
                {
                    material=new Material(source);owned.Add(material);replacements[source]=material;
                    material.SetTexture("_BaseMap",industrial?metal:stone);material.SetTextureScale("_BaseMap",new Vector2(3,3));
                    material.SetFloat("_Smoothness",industrial?.32f:desert?.08f:.18f);material.SetFloat("_Metallic",industrial?.35f:0);
                    material.SetColor("_BaseColor",Color.Lerp(source.color,desert?new Color(.55f,.43f,.31f):new Color(.43f,.45f,.46f),.32f));
                    renderer.sharedMaterial=material;
                }
                else renderer.sharedMaterial=material;
            }
            steel=Material(new Color(.13f,.16f,.18f),metal,.4f,.5f);
            glass=Material(new Color(.1f,.23f,.3f),null,.9f,.65f);
            concrete=Material(new Color(.36f,.35f,.31f),stone,.12f,0);
            leaves=Material(new Color(.13f,.25f,.12f),stone,.05f,0);
            wood=Material(new Color(.3f,.18f,.095f),stone,.08f,0);
            foreach(var renderer in originals)
            {
                string title=renderer.name.ToLowerInvariant();var bounds=renderer.bounds;
                if(title.Contains("roof block")||title.Contains("distant skyline")||title.Contains("stack building"))Facade(bounds);
                if(title.Contains("ac cover")||title.Contains("cargo crate")||title.Contains("server"))Vents(bounds);
                if((title.Contains("catwalk")||title.Contains("bridge"))&&bounds.size.y<1&&bounds.size.x>8)
                {
                    for(float x=bounds.min.x+.7f;x<bounds.max.x-.5f;x+=3)
                        for(int side=-1;side<=1;side+=2)Piece("Safety post",new Vector3(x,bounds.max.y+.45f,bounds.center.z+side*(bounds.extents.z-.15f)),new Vector3(.07f,.9f,.07f),steel);
                    for(int side=-1;side<=1;side+=2)Piece("Safety rail",new Vector3(bounds.center.x,bounds.max.y+.88f,bounds.center.z+side*(bounds.extents.z-.15f)),new Vector3(bounds.size.x-.5f,.06f,.06f),steel);
                }
            }
            for(int side=-1;side<=1;side+=2)for(int z=-22;z<=22;z+=22)
            {
                float x=side*37;
                if(natural)
                {
                    Piece("Timber bench",new Vector3(x,.5f,z),new Vector3(1.1f,.16f,2),wood,true);
                    Piece("Bench leg",new Vector3(x,.24f,z-.7f),new Vector3(.8f,.5f,.12f),steel,true);
                    Piece("Bench leg",new Vector3(x,.24f,z+.7f),new Vector3(.8f,.5f,.12f),steel,true);
                    Piece("Stone planter",new Vector3(x,.3f,z+4),new Vector3(1.3f,.6f,1.3f),concrete,true);
                    var shrub=Piece("Ground foliage",new Vector3(x,.85f,z+4),new Vector3(1.5f,1,1.5f),leaves);if(shrub)shrub.transform.rotation=Quaternion.Euler(0,z*11,0);
                }
                else
                {
                    Piece("Service cabinet",new Vector3(x,.85f,z+4),new Vector3(.85f,1.7f,.65f),steel,true);
                    Piece("Service door",new Vector3(x-side*.44f,.85f,z+4),new Vector3(.025f,1.4f,.5f),concrete);
                    Piece("Maintenance conduit",new Vector3(x,.04f,z),new Vector3(.08f,.07f,7),steel);
                }
            }
            // Context outside the playable boundary creates a horizon without altering routes.
            var random=new System.Random(1907+(int)map);
            for(int i=0;i<18;i++)
            {
                float angle=i*Mathf.PI/9,radius=54+random.Next(10);var pos=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                if(natural)
                {
                    Piece("Distant tree trunk",pos+Vector3.up*5,new Vector3(.8f,10,.8f),wood);
                    Piece("Distant tree canopy",pos+Vector3.up*10,new Vector3(6,7,6),leaves);
                }
                else if(desert)Piece("Distant rock escarpment",pos+Vector3.up*4,new Vector3(9,8+random.Next(7),8),concrete);
                else {float h=9+random.Next(23);var b=new Bounds(pos+Vector3.up*(h*.5f),new Vector3(8,h,8));Piece("City backdrop",b.center,b.size,concrete);Facade(b);}
            }
        }
        void Facade(Bounds b)
        {
            for(float y=b.min.y+1.3f;y<b.max.y-.4f;y+=2.4f)
                for(float x=b.min.x+1;x<b.max.x-.5f;x+=2)
                    for(int side=-1;side<=1;side+=2)Piece("Inset window",new Vector3(x,y,b.center.z+side*(b.extents.z+.015f)),new Vector3(.9f,1.1f,.03f),glass);
            Piece("Roof parapet",new Vector3(b.center.x,b.max.y+.12f,b.min.z),new Vector3(b.size.x,.24f,.18f),concrete);
        }
        void Vents(Bounds b)
        {for(int i=0;i<5;i++)Piece("Vent grille",new Vector3(b.center.x,b.center.y+(i-2)*.12f,b.max.z+.02f),new Vector3(Mathf.Min(b.size.x*.7f,1.5f),.045f,.04f),steel);}
        GameObject Piece(string title,Vector3 position,Vector3 scale,Material material,bool collision=false)
        {
            if(budget--<=0)return null;
            var o=GameObject.CreatePrimitive(title.Contains("canopy")||title.Contains("foliage")?PrimitiveType.Sphere:PrimitiveType.Cube);o.name=title;o.transform.SetParent(detail,false);o.transform.localPosition=position;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=material;if(!collision){var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);}return o;
        }
        Material Material(Color color,Texture texture,float smooth,float metallic)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));m.color=color;m.SetTexture("_BaseMap",texture);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metallic);owned.Add(m);return m;}
        Texture2D Texture(int style)
        {
            const int size=128;var t=new Texture2D(size,size,TextureFormat.RGB24,true){name="Original procedural surface "+style,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var random=new System.Random(731+style);var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float noise=(float)random.NextDouble()*.12f;
                bool seam=style==1?x%32<2:y%32<2||((x+(y/32%2)*16)%64<2);
                float value=(seam?.47f:.85f)+noise+(style==1?Mathf.Sin(y*.9f)*.025f:0);pixels[y*size+x]=new Color(value,value,value);
            }
            t.SetPixels(pixels);t.Apply(true,true);textures.Add(t);return t;
        }
        void OnDestroy(){foreach(var m in owned)if(m)Destroy(m);foreach(var t in textures)if(t)Destroy(t);}
    }
}
