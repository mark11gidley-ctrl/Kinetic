using System;
using ParkourTag.Arena;
static class ContactTests
{
    public static void Run()
    {
        int checks=0;
        void Check(bool ok,string label){checks++;if(!ok)throw new Exception("CONTACT: "+label);}
        Check(ContactRules.InArc(2.2f,.45f),"edge of reach and cone is hittable");
        Check(!ContactRules.InArc(2.21f,1),"outside reach");
        Check(!ContactRules.InArc(1,.44f),"outside attack cone");
        Check(!ContactRules.InArc(-1,1),"invalid negative distance");
        Check(!ContactRules.InArc(float.NaN,1)&&!ContactRules.InArc(1,float.NaN),"invalid geometry rejected");
        Check(ContactRules.Blocks(true,.25f)&&!ContactRules.Blocks(true,.24f),"directional guard boundary");
        Check(!ContactRules.Blocks(false,1)&&!ContactRules.Blocks(true,-1),"unguarded and rear hits pass");
        Check(ContactRules.Counter(true,0)&&ContactRules.Counter(true,.18f),"fresh guard timing window");
        Check(!ContactRules.Counter(true,.181f)&&!ContactRules.Counter(false,.05f),"late and absent guards cannot counter");
        Check(!ContactRules.Counter(true,-.01f)&&!ContactRules.Counter(true,float.NaN),"invalid guard age rejected");
        Check(ContactRules.Impulse(100,false)==9&&ContactRules.Impulse(-100,false)==6,"bounded momentum impulse");
        Check(ContactRules.Impulse(100,true)==1.2f,"guard absorbs most impulse");
        Check(ContactRules.Impulse(float.PositiveInfinity,false)==6,"nonfinite speed cannot amplify impulse");
        var prefs=new ArenaPreferences{CameraDistance=float.NaN};prefs.Validate();Check(prefs.CameraDistance==3.5f,"camera distance migrates safely");
        prefs.CameraDistance=100;prefs.Validate();Check(prefs.CameraDistance==6,"camera distance is bounded");
        Console.WriteLine("PASS: "+checks+" contact-combat and camera preference assertions.");
    }
}
