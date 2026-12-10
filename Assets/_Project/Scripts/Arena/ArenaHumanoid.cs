using ParkourTag.Movement;
using UnityEngine;

namespace ParkourTag.Arena
{
    // Presentation only: the motor capsule remains the authoritative collision shape.
    public sealed class ArenaHumanoid : MonoBehaviour
    {
        Transform rig, chest, head, hips;
        readonly Transform[,] limbs=new Transform[4,3];
        readonly Vector3[] ends=new Vector3[4];
        readonly Vector3[] joints=new Vector3[4];
        Material rubber, visor;
        Vector3 previous, velocity, lastVelocity;
        float phase, compression, compressionSpeed, lean, stepAt;
        bool grounded, initialized;
        public Vector3 CameraOffset {get;private set;}
        public float CameraRoll {get;private set;}
        public Transform Head=>head;
        public void Build(ArenaRunner runner)
        {
            rig=new GameObject("Articulated athlete").transform;rig.SetParent(transform,false);
            rubber=new Material(runner.BodyMaterial){color=new Color(.035f,.045f,.055f)};
            rubber.SetFloat("_Smoothness",.24f);
            visor=new Material(runner.BodyMaterial){color=new Color(.07f,.15f,.19f)};
            visor.SetFloat("_Metallic",.65f);visor.SetFloat("_Smoothness",.88f);
            hips=Shape("Pelvis",PrimitiveType.Cube,new Vector3(0,.92f,0),new Vector3(.36f,.22f,.26f),rubber,runner);
            chest=Shape("Torso",PrimitiveType.Capsule,new Vector3(0,1.25f,0),new Vector3(.46f,.29f,.31f),runner.BodyMaterial,runner);
            runner.Body=chest.GetComponent<Renderer>();
            Shape("Chest plate",PrimitiveType.Cube,new Vector3(0,1.31f,.14f),new Vector3(.35f,.28f,.05f),runner.BodyMaterial,runner).SetParent(chest,true);
            head=Shape("Helmet",PrimitiveType.Sphere,new Vector3(0,1.66f,0),new Vector3(.29f,.35f,.29f),runner.BodyMaterial,runner);
            Shape("Face shield",PrimitiveType.Sphere,new Vector3(0,1.68f,.12f),new Vector3(.255f,.17f,.11f),visor,runner).SetParent(head,true);
            Shape("Neck",PrimitiveType.Capsule,new Vector3(0,1.48f,0),new Vector3(.14f,.09f,.14f),rubber,runner).SetParent(chest,true);
            for(int i=0;i<4;i++)
            {
                bool leg=i<2;float side=i%2==0?-1:1;
                joints[i]=new Vector3(side*(leg?.13f:.31f),leg?.9f:1.4f,0);
                limbs[i,0]=Shape((leg?"Thigh":"Upper arm")+i,PrimitiveType.Capsule,Vector3.zero,Vector3.one,runner.BodyMaterial,runner);
                limbs[i,1]=Shape((leg?"Shin":"Forearm")+i,PrimitiveType.Capsule,Vector3.zero,Vector3.one,runner.BodyMaterial,runner);
                limbs[i,2]=Shape((leg?"Boot":"Glove")+i,PrimitiveType.Cube,Vector3.zero,leg?new Vector3(.17f,.14f,.31f):new Vector3(.13f,.18f,.12f),rubber,runner);
            }
            previous=transform.position;initialized=true;
        }
        Transform Shape(string title,PrimitiveType type,Vector3 position,Vector3 scale,Material material,ArenaRunner runner)
        {
            var o=GameObject.CreatePrimitive(type);o.name=title;
            var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
            o.layer=runner.LocalSlot>=0?30+runner.LocalSlot:0;
            o.transform.SetParent(rig,false);o.transform.localPosition=position;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=material;return o.transform;
        }
        public void Present(ArenaRunner runner,bool remote,bool frozen,bool eliminated,bool active,bool reduced,bool footIK,int mask,float dt)
        {
            if(!initialized||dt<=0)return;
            rig.gameObject.SetActive(runner.CloakUntil<=Time.time);
            Vector3 delta=transform.position-previous;previous=transform.position;
            bool teleport=delta.sqrMagnitude>16;
            Vector3 measured=remote?delta/Mathf.Max(.001f,dt):runner.Character.IsInitialized?runner.Character.Motor.State.Velocity:Vector3.zero;
            if(teleport){velocity=lastVelocity=Vector3.zero;compression=compressionSpeed=0;}
            else velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(measured,40),1-Mathf.Exp(-12*dt));
            bool onGround=remote?runner.PoseGrounded:runner.Character.IsInitialized&&runner.Character.Motor.State.Grounded;
            var state=remote?(MovementStateId)Mathf.Clamp(runner.PoseState,0,9):runner.Character.IsInitialized?runner.Character.Motor.State.StateId:MovementStateId.Grounded;
            bool crouch=remote?runner.PoseCrouched:runner.Character.IsInitialized&&runner.Character.Motor.State.Crouched;
            if(!grounded&&onGround&&!teleport)compressionSpeed-=Mathf.Clamp(-lastVelocity.y*.12f,0,1.8f);
            grounded=onGround;lastVelocity=velocity;
            float tick=Mathf.Min(dt,.04f);compressionSpeed+=(-90*compression-16*compressionSpeed)*tick;
            compression=Mathf.Clamp(compression+compressionSpeed*tick,-.18f,.06f);
            Vector3 local=transform.InverseTransformDirection(velocity);float speed=new Vector2(local.x,local.z).magnitude;
            if(active&&!frozen&&!eliminated)phase+=speed*dt*2.5f;
            float stride=Mathf.Clamp01(speed/8),cycle=Mathf.Sin(phase);
            float duck=crouch?.36f:0;
            bool slide=state==MovementStateId.Slide,climb=state==MovementStateId.WallClimb||state==MovementStateId.LedgeHang||state==MovementStateId.Mantle;
            if(slide)duck=.52f;if(eliminated)duck=.62f;
            float bodyY=duck-compression;
            rig.localPosition=new Vector3(0,-bodyY+(active&&!reduced?Mathf.Sin(phase*2)*stride*.018f:0),0);
            // Compact roll/stagger poses avoid spinning the entire body through the floor.
            if(state==MovementStateId.Roll){rig.localPosition+=Vector3.down*.24f;duck=Mathf.Max(duck,.35f);}
            lean=Mathf.Lerp(lean,Mathf.Clamp(-local.x*1.3f,-12,12),1-Mathf.Exp(-7*dt));
            chest.localRotation=Quaternion.Euler(state==MovementStateId.Roll?55:state==MovementStateId.Stagger?-12:slide?-35:climb?-12:crouch?22:stride*8,0,reduced?0:lean*.5f);
            head.localRotation=Quaternion.Euler(Mathf.Clamp(runner.Pitch,-45,45)*.55f,0,reduced?0:-lean*.25f);
            hips.localRotation=Quaternion.Euler(0,active?cycle*stride*5:0,0);
            for(int i=0;i<4;i++)
            {
                bool leg=i<2;float side=i%2==0?-1:1;
                float swing=Mathf.Sin(phase+(i%2)*Mathf.PI)*(leg?1:-1);
                Vector3 start=joints[i];
                Vector3 end=leg?new Vector3(side*.14f,.09f+duck,0):new Vector3(side*.36f,.85f,0);
                if(active&&!frozen&&!eliminated)
                {
                    if(leg){end.z=swing*stride*.35f*Mathf.Clamp(local.z/2,-1,1);end.x+=swing*stride*.16f*Mathf.Clamp(local.x/2,-1,1);end.y+=Mathf.Max(0,-swing)*stride*.18f;}
                    else {end.z=swing*stride*.33f;end.y+=stride*.09f;}
                    if(!onGround&&leg){end.y+=.12f;end.z+=side*.12f;}
                    if(slide){if(leg){end.z=.5f;end.y=.5f;}else{end.y=.92f;end.z=-.3f;}}
                    if(climb){end=leg?new Vector3(side*.18f,.45f,.22f):new Vector3(side*.27f,1.95f,.28f);}
                    if(state==MovementStateId.WallRun&&!leg){end.y=1.25f;end.x=side*.57f;}
                    if(runner.Guarding&&!leg){end=new Vector3(side*.18f,1.48f,.35f);}
                    if(runner.AttackPoseUntil>Time.time&&!leg&&i==3){end=new Vector3(.22f,1.35f,.62f);}
                }
                if(eliminated&&leg){end.z=.3f;end.y=.64f;}
                if(leg&&footIK&&onGround&&!slide&&active)
                {
                    var world=rig.TransformPoint(end);
                    if(Physics.Raycast(world+Vector3.up*.3f,Vector3.down,out var hit,.65f,mask,QueryTriggerInteraction.Ignore)&&hit.normal.y>.55f)
                        end.y+=Mathf.Clamp(hit.point.y+.07f-world.y,-.12f,.16f);
                }
                ends[i]=Vector3.Lerp(ends[i],end,1-Mathf.Exp(-24*dt));
                float upper=leg?.44f:.30f,lower=leg?.43f:.29f;
                Vector3 bend=leg?Vector3.forward:Vector3.back;
                Vector3 knee=Joint(start,ends[i],upper,lower,bend);
                Segment(limbs[i,0],start,knee,leg?.145f:.115f);Segment(limbs[i,1],knee,ends[i],leg?.115f:.095f);
                limbs[i,2].localPosition=ends[i]+(leg?new Vector3(0,-.015f,.07f):Vector3.zero);
                limbs[i,2].localRotation=Quaternion.Euler(leg?0:12,0,0);
            }
            CameraOffset=reduced?Vector3.zero:new Vector3(0,compression*.3f+(active&&onGround?Mathf.Sin(phase*2)*stride*.012f:0),0);
            CameraRoll=reduced?0:lean*.12f;
            if(active&&!frozen&&!eliminated&&onGround&&speed>1.2f&&Time.time>=stepAt)
            {stepAt=Time.time+Mathf.Clamp(.48f-speed*.025f,.2f,.44f);runner.Footsteps?.Step(mask,speed);}
        }
        static Vector3 Joint(Vector3 start,Vector3 target,float a,float b,Vector3 bend)
        {
            Vector3 v=target-start;float d=Mathf.Clamp(v.magnitude,.02f,a+b-.002f);Vector3 dir=v.sqrMagnitude>.0001f?v.normalized:Vector3.down;
            float along=(a*a-b*b+d*d)/(2*d);Vector3 pole=Vector3.ProjectOnPlane(bend,dir).normalized;
            if(pole.sqrMagnitude<.01f)pole=Vector3.right;
            return start+dir*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        }
        static void Segment(Transform part,Vector3 a,Vector3 b,float width)
        {var v=b-a;part.localPosition=(a+b)*.5f;part.localRotation=Quaternion.FromToRotation(Vector3.up,v);part.localScale=new Vector3(width,v.magnitude*.5f,width);}
        void OnDestroy(){if(rubber)Destroy(rubber);if(visor)Destroy(visor);}
    }
}
