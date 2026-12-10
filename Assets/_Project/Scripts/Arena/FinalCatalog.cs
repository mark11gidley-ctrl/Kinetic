using System;
namespace ParkourTag.Arena
{
    public static class FinalCatalog
    {
        public const int SkillCount=24,ModeCount=22,MapCount=45,WorkshopId=28;
        public const long AuthoredMask=((1L<<45)-1)&~(1L<<WorkshopId);
        public static int NextAuthored(int current,int steps)
        {
            current=Math.Max(0,Math.Min(MapCount-1,current));
            for(int i=0;i<steps;i++){current=(current+1)%MapCount;if(current==WorkshopId)current=(current+1)%MapCount;}return current;
        }
        public static float[] DefaultCooldowns()=>new float[]{6,12,8,10,10,8,14,16,10,5,12,16,12,14,18,9,7,16,18,12,14,12,16,20};
    }
}
