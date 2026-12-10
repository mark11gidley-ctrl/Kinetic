using System;
using System.Linq;
namespace ParkourTag.Arena
{
    // Pure helpers shared by UI, network admission and tests.
    public static class LobbyPolicy
    {
        public static string CleanRoom(string value)=>new string((value??"").ToUpperInvariant().Where(c=>c>='A'&&c<='Z'||c>='0'&&c<='9').Take(16).ToArray());
        public static bool CanStart(bool requireReady,bool[] bots,bool[] locals,bool[] ready)
        {
            if(bots==null||locals==null||ready==null||bots.Length<2||bots.Length!=locals.Length||bots.Length!=ready.Length)return false;
            for(int i=0;i<bots.Length;i++)if(requireReady&&!bots[i]&&!locals[i]&&!ready[i])return false;
            return true;
        }
        public static bool ValidInput(float x,float y,float yaw,float pitch)=>MatchRules.Finite(x)&&MatchRules.Finite(y)&&MatchRules.Finite(yaw)&&MatchRules.Finite(pitch);
    }
}
