using System.Collections.Generic;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed class ArenaPhysicsLab : MonoBehaviour
    {
        sealed class Prop {public Rigidbody Body;public Vector3 Position,Velocity,Angular;public Quaternion Rotation;}
        readonly List<Prop> props=new List<Prop>();
        readonly List<Material> materials=new List<Material>();
        readonly Collider[] hits=new Collider[32];
        bool suspended;
        public Vector3 Spawn(int id)=>new Vector3(-12+id*3,30.2f,-13);
        public void Build()
        {
            Material floor=MakeMaterial(new Color(.28f,.31f,.33f)),orange=MakeMaterial(new Color(.8f,.4f,.1f)),blue=MakeMaterial(new Color(.13f,.38f,.55f));
            Static("Physics deck",new Vector3(0,29.5f,0),new Vector3(40,1,40),floor);
            for(int side=-1;side<=1;side+=2){Static("Deck wall",new Vector3(side*20,31,0),new Vector3(.5f,3,40),floor);Static("Deck wall",new Vector3(0,31,side*20),new Vector3(40,3,.5f),floor);}
            for(int x=0;x<3;x++)for(int y=0;y<3;y++)Dynamic("Pushable crate",PrimitiveType.Cube,new Vector3(-7+x*1.05f,30.52f+y*1.04f,3),Vector3.one,orange,8);
            for(int i=0;i<12;i++)Dynamic("Domino",PrimitiveType.Cube,new Vector3(2+i*.65f,30.6f,5),new Vector3(.18f,1.2f,.7f),blue,2);
            for(int i=0;i<4;i++)Dynamic("Rolling barrel",PrimitiveType.Cylinder,new Vector3(-6+i*1.5f,30.7f,-4),new Vector3(.75f,.65f,.75f),blue,12);
            for(int i=0;i<4;i++)Dynamic("Bounce ball",PrimitiveType.Sphere,new Vector3(5+i,32+i*.5f,-4),Vector3.one*.65f,orange,2);
            Static("Pendulum support",new Vector3(12,34,10),new Vector3(.3f,8,.3f),floor);
            Static("Pendulum beam",new Vector3(10,38,10),new Vector3(4.5f,.25f,.25f),floor);
            var bag=Dynamic("Jointed training bag",PrimitiveType.Capsule,new Vector3(8,34.5f,10),new Vector3(.8f,1.2f,.8f),orange,20);
            var hinge=bag.gameObject.AddComponent<HingeJoint>();hinge.anchor=new Vector3(0,2.9f,0);hinge.axis=Vector3.forward;hinge.useLimits=true;hinge.limits=new JointLimits{min=-65,max=65};
            var plank=Dynamic("Balance plank",PrimitiveType.Cube,new Vector3(-9,31.3f,11),new Vector3(7,.25f,2),blue,35);
            Static("Balance fulcrum",new Vector3(-9,30.55f,11),new Vector3(.4f,1.1f,1.5f),floor);
            var joint=plank.gameObject.AddComponent<HingeJoint>();joint.anchor=Vector3.zero;joint.axis=Vector3.forward;joint.useLimits=true;joint.limits=new JointLimits{min=-18,max=18};
            var ramp=Static("Launch experiment ramp",new Vector3(4,31,12),new Vector3(4,.3f,8),floor);ramp.transform.rotation=Quaternion.Euler(-16,0,0);
            var bounce=new PhysicsMaterial("Lab bounce"){bounciness=.72f,dynamicFriction=.45f,staticFriction=.55f,bounceCombine=PhysicsMaterialCombine.Maximum};
            ownedPhysics=bounce;
            foreach(var p in props)if(p.Body.name.Contains("ball"))p.Body.GetComponent<Collider>().sharedMaterial=bounce;
        }
        PhysicsMaterial ownedPhysics;
        Material MakeMaterial(Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")){color=color};materials.Add(m);return m;}
        GameObject Static(string title,Vector3 position,Vector3 scale,Material material)
        {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=title;o.transform.SetParent(transform,false);o.transform.position=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;return o;}
        Rigidbody Dynamic(string title,PrimitiveType primitive,Vector3 position,Vector3 scale,Material material,float mass)
        {
            var o=GameObject.CreatePrimitive(primitive);o.name=title;o.transform.SetParent(transform,false);o.transform.position=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;
            var body=o.AddComponent<Rigidbody>();body.mass=mass;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.maxAngularVelocity=12;
            props.Add(new Prop{Body=body,Position=position,Rotation=o.transform.rotation});return body;
        }
        public void ResetProps()
        {foreach(var p in props){p.Body.position=p.Position;p.Body.rotation=p.Rotation;if(!p.Body.isKinematic){p.Body.linearVelocity=Vector3.zero;p.Body.angularVelocity=Vector3.zero;}p.Body.WakeUp();}Physics.SyncTransforms();}
        public void Suspend(bool pause)
        {if(suspended==pause)return;suspended=pause;foreach(var p in props){if(pause){p.Velocity=p.Body.linearVelocity;p.Angular=p.Body.angularVelocity;p.Body.isKinematic=true;}else{p.Body.isKinematic=false;p.Body.linearVelocity=p.Velocity;p.Body.angularVelocity=p.Angular;}}}
        public void Push(ArenaRunner a)
        {
            if(!a.Character.IsInitialized)return;var v=a.Character.Motor.State.HorizontalVelocity;if(v.sqrMagnitude<.5f)return;
            int count=Physics.OverlapCapsuleNonAlloc(a.transform.position+Vector3.up*.4f,a.transform.position+Vector3.up*1.3f,.65f,hits,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(hits[i].attachedRigidbody is Rigidbody body&&!body.isKinematic&&body.transform.IsChildOf(transform))
                body.AddForceAtPosition(Vector3.ClampMagnitude(v,10)*Mathf.Min(body.mass,12)*Time.fixedDeltaTime*6,a.transform.position+Vector3.up*.8f,ForceMode.Impulse);
            foreach(var p in props)if(p.Body.position.y<20){p.Body.position=p.Position;p.Body.linearVelocity=Vector3.zero;p.Body.angularVelocity=Vector3.zero;}
        }
        public void Shove(Vector3 origin,Vector3 forward)
        {
            int count=Physics.OverlapSphereNonAlloc(origin,2.5f,hits,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(hits[i].attachedRigidbody is Rigidbody body&&!body.isKinematic&&body.transform.IsChildOf(transform)&&Vector3.Dot((body.worldCenterOfMass-origin).normalized,forward)>.35f)
                body.AddForceAtPosition((forward+Vector3.up*.12f)*Mathf.Min(body.mass,12)*4,origin,ForceMode.Impulse);
        }
        void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);if(ownedPhysics)Destroy(ownedPhysics);}
    }
    public sealed partial class ArenaGame
    {
        ArenaPhysicsLab physicsLab;
        void StartPhysicsPlayground()
        {
            if(net!=null){status="Disconnect from multiplayer before starting the offline physics playground.";return;}
            EndTrial();ApplyPreset(4);Settings.Practice=true;Settings.ContactCombat=true;Settings.RoundSeconds=900;MapChoice=ArenaMap.Training;botCount=1;localCount=1;BuildMap();Lobby();Begin();
            physicsLab=new GameObject("Offline physics playground").AddComponent<ArenaPhysicsLab>();physicsLab.Build();
            foreach(var a in Runners)a.Character.Teleport(physicsLab.Spawn(a.Id),0);
            countdown=0;status="Physics playground: push props, right-click to shove, hold G to guard, R resets props, V changes camera.";
        }
        void ClosePhysicsPlayground()
        {
            if(!physicsLab)return;physicsLab.gameObject.SetActive(false);Destroy(physicsLab.gameObject);physicsLab=null;
            foreach(var a in Runners)if(a.Character.IsInitialized)a.Character.Teleport(Map.Spawns[a.Id%Map.Spawns.Count],a.Yaw);
        }
    }
}
