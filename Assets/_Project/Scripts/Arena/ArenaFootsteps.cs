using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed class ArenaFootsteps : MonoBehaviour
    {
        static AudioClip stone,metal,soil;
        static int users;
        AudioSource source;
        public float Volume=.35f;
        void Awake()
        {
            if(users++==0){stone=Make("Original stone step",170,1);metal=Make("Original metal step",420,2);soil=Make("Original soil step",85,3);}
            source=gameObject.AddComponent<AudioSource>();source.spatialBlend=1;source.minDistance=1;source.maxDistance=20;source.rolloffMode=AudioRolloffMode.Linear;
        }
        public void Step(int mask,float speed)
        {
            AudioClip clip=stone;
            if(Physics.Raycast(transform.position+Vector3.up*.4f,Vector3.down,out var hit,.9f,mask,QueryTriggerInteraction.Ignore))
            {
                string surface=hit.collider.name.ToLowerInvariant();
                var tag=hit.collider.GetComponent<ArenaSurface>();
                if(tag)clip=tag.Kind==1?metal:tag.Kind==2?soil:stone;
                else if(surface.Contains("steel")||surface.Contains("catwalk")||surface.Contains("cargo")||surface.Contains("gantry"))clip=metal;
                else if(surface.Contains("garden")||surface.Contains("sand")||surface.Contains("grass"))clip=soil;
            }
            source.volume=Volume*.32f;source.pitch=.94f+Mathf.Repeat(Time.time*13,.12f);source.PlayOneShot(clip,Mathf.Clamp(speed/8,.3f,1));
        }
        static AudioClip Make(string title,float frequency,int seed)
        {
            const int rate=22050;var samples=new float[3308];var random=new System.Random(seed);
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate;float envelope=Mathf.Exp(-t*35);samples[i]=((float)random.NextDouble()-.5f)*envelope*.45f+Mathf.Sin(t*frequency*Mathf.PI*2)*envelope*.13f;}
            var clip=AudioClip.Create(title,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void OnDestroy(){if(--users==0){Destroy(stone);Destroy(metal);Destroy(soil);stone=metal=soil=null;}}
    }
}
